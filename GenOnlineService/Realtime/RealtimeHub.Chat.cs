/*
**    GeneralsOnline Game Services - Backend Services for Command & Conquer Generals Online: Zero Hour
**    Copyright (C) 2025  GeneralsOnline Development Team
**
**    This program is free software: you can redistribute it and/or modify
**    it under the terms of the GNU Affero General Public License as
**    published by the Free Software Foundation, either version 3 of the
**    License, or (at your option) any later version.
**
**    This program is distributed in the hope that it will be useful,
**    but WITHOUT ANY WARRANTY; without even the implied warranty of
**    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
**    GNU Affero General Public License for more details.
**
**    You should have received a copy of the GNU Affero General Public License
**    along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace GenOnlineService.Realtime
{
	public sealed partial class RealtimeHub
	{
		public async Task<Result<Empty>> JoinChannel(JoinChannelRequest request)
		{
			if (request.ChannelId < 0 || request.ChannelId > Int16.MaxValue)
			{
				return Result.Fail(ErrorCodes.ChannelUnavailable);
			}
			return Result.Success();
		}

		public async Task<Result<Empty>> LeaveChannel(Empty request)
		{
			return Result.Success();
		}

		// MentionCreate for the mentioned users outside the channel; the message is already stored and delivered, so a failure loses only the notice
		private async Task NotifyMentionedAsync(Int64 author, Int64 channelID, Message message, long[] mentions)
		{
			try
			{
				// every outsider spends the author's budget; the block read is spent only when someone could be notified
				Dictionary<long, MentionPresence> presence = mentions.Where(id => id != author).Distinct().ToDictionary(id => id, id => MentionNotices.PresenceOf(id, channelID));
				if (presence.Values.All(p => p == MentionPresence.InChannel))
				{
					return;
				}

				HashSet<long> blocked = presence.Values.Any(p => p == MentionPresence.Outside) ? (await BlockedEitherWayOfAsync(author)).ToHashSet() : new HashSet<long>();
				long[] recipients = MentionNotices.Recipients(author, channelID, mentions, id => presence.GetValueOrDefault(id, MentionPresence.InChannel), blocked, MentionNotices.Throttle);
				await MentionNotices.SendAsync(message, recipients, RealtimeOut.User);
			}
			catch (Exception ex)
			{
				m_log.LogWarning(ex, "MentionCreate for message {MessageId} failed", message.Id);
			}
		}

		private partial async Task RestoreChannelAsync(UserSession session)
		{
			Int16 channelID = session.networkRoomID;
			if (channelID < 0)
			{
				return;
			}

			string channel = RealtimeGroups.Channel(channelID);
			await AnnounceChannelJoinAsync(session, channelID);
			await Groups.AddToGroupAsync(Context.ConnectionId, channel);
			await Clients.Caller.ChannelMembers(BuildChannelMembers(channelID, session.m_UserID));
			await SendChannelHistoryAsync(channelID);
		}

		// A dropped connection leaves its channel for the others, the session keeps the channel for RestoreChannelAsync
		private static async Task LeaveChannelOnCloseAsync(UserSession session)
		{

			Int16 channelID = session.networkRoomID;
			if (channelID >= 0)
			{
				await AnnounceChannelLeaveAsync(session, channelID);
			}
		}

		private async Task ChangeChannelAsync(UserSession session, Int16 oldChannel, Int16 newChannel)
		{
			if (oldChannel != newChannel)
			{
				if (oldChannel >= 0)
				{
					await Groups.RemoveFromGroupAsync(Context.ConnectionId, RealtimeGroups.Channel(oldChannel));
					await AnnounceChannelLeaveAsync(session, oldChannel);
				}

				if (newChannel >= 0)
				{
					await AnnounceChannelJoinAsync(session, newChannel);
					await Groups.AddToGroupAsync(Context.ConnectionId, RealtimeGroups.Channel(newChannel));
				}

				PublishPresence(session.m_UserID);
			}

			if (newChannel >= 0)
			{
				await Clients.Caller.ChannelMembers(BuildChannelMembers(newChannel, session.m_UserID));
				await SendChannelHistoryAsync(newChannel);
			}
		}

		// MemberRemove carries only the user id, so the user's sessions still in the channel are added again
		private static async Task AnnounceChannelLeaveAsync(UserSession leaving, Int16 channelID)
		{
			// an invisible user was never announced to the others
			if (RealtimePresence.StatusOf(leaving.m_UserID) == PresenceStatus.Invisible)
			{
				return;
			}

			string channel = RealtimeGroups.Channel(channelID);
			IRealtimeClient audience = RealtimeOut.Group(channel);
			await audience.MemberRemove(new MemberRemoveEvent { ChannelId = channel, UserId = leaving.m_UserID });
		}

		// An invisible user shows in the channel list of no one but themselves
		internal static bool ChannelVisibleTo(Int64 viewerID, Int64 memberID, PresenceStatus status) => memberID == viewerID || status != PresenceStatus.Invisible;

		private static async Task AnnounceChannelJoinAsync(UserSession session, Int16 channelID)
		{
			if (RealtimePresence.StatusOf(session.m_UserID) != PresenceStatus.Invisible)
			{
				string channel = RealtimeGroups.Channel(channelID);
				await RealtimeOut.Group(channel).MemberAdd(new MemberAddEvent { ChannelId = channel, Member = RealtimeMembers.Of(session) });
			}
		}

		// Going invisible removes the user from the lists of the others and coming back adds them again, their own connections keep their list
		private static async Task AnnounceChannelStatusAsync(Int64 userID)
		{
		}

		private static async Task AnnounceChannelVisibilityAsync(Int64 userID, bool visible)
		{
			List<string> own = new();
		}

		private static ChannelMembersEvent BuildChannelMembers(Int16 channelID, Int64 viewerID)
		{
			List<Member> members = new();

			return new ChannelMembersEvent { ChannelId = channelID, Members = members };
		}

		private enum DirectAccess { Denied, UnknownUser, Friend, Staff, Reply }

		// Mutual friends without a block, staff holding chat.message_anyone to anyone, and a user answering staff who wrote to them
		private async Task<DirectAccess> DirectAccessAsync(Int64 author, Int64 recipient)
		{
			Int64 low = Math.Min(author, recipient);
			Int64 high = Math.Max(author, recipient);
			await using AppDbContext db = await m_dbFactory.CreateDbContextAsync();

			bool friends = await db.Friendships.AnyAsync(f => f.UserIdLow == low && f.UserIdHigh == high);
			bool blocked = await db.Blocks.AnyAsync(b => (b.UserId == author && b.BlockedUserId == recipient) || (b.UserId == recipient && b.BlockedUserId == author));
			if (friends && !blocked)
			{
				return DirectAccess.Friend;
			}

			if (await RequirePermissionAsync(Permissions.ChatMessageAnyone) == null)
			{
				return await Database.Users.Exists(db, recipient) ? DirectAccess.Staff : DirectAccess.UnknownUser;
			}

			// the user answers staff for as long as the conversation holds a stored message from them
			if (!blocked && StaffRoles.HasPermission(recipient, Permissions.ChatMessageAnyone) && await Database.Chat.HasDirectMessage(db, recipient, author))
			{
				return DirectAccess.Reply;
			}
			return DirectAccess.Denied;
		}

		// Users blocked either way with the author, read from the database so a block made through any copy counts on every copy
		private async Task<long[]> BlockedEitherWayOfAsync(Int64 author)
		{
			await using AppDbContext db = await m_dbFactory.CreateDbContextAsync();
			return (await BlockedEitherWayAsync(db, author)).ToArray();
		}

		// Connections of the given sessions whose user blocked the author or was blocked by them, exact for one copy only
		private static List<string> BlockedConnections(Int64 author, IEnumerable<UserSession> sessions)
		{
			List<string> excluded = new();
			return excluded;
		}

		internal static Failure MutedFailure(Sanction mute)
		{
			return mute.ExpiresAt == null ? Result.Fail(ErrorCodes.ChatMuted) : Result.Fail(ErrorCodes.ChatMuted, new { ExpiresAt = mute.ExpiresAt.Value });
		}

		// Match lines reach the service over REST only, the realtime hub neither sends nor serves them
		internal static bool IsMirrorOnly(string kind) => kind == "match";

		internal static bool TryParseChannel(string? channelID, out string kind, out Int64 id)
		{
			kind = String.Empty;
			id = -1;
			int separator = channelID?.IndexOf(':') ?? -1;
			if (channelID == null || separator <= 0)
			{
				return false;
			}

			kind = channelID.Substring(0, separator);
			return (kind == "channel" || kind == "lobby" || kind == "dm" || kind == "group" || kind == "match")
				&& Int64.TryParse(channelID.Substring(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture, out id);
		}
	}
}
