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
using System.Text.Json;

namespace GenOnlineService.Realtime
{
	// Stored chat, protocol sections 5.1 and 6.2
	public sealed partial class RealtimeHub
	{
		private const int DefaultHistorySize = 50;
		private const int LobbyHistorySize = 50;
		private const int DirectConversationsMax = 50;

		// under 64 KB with room for the event envelope
		private const int HistoryEventBudget = 64 * 1024 - 512;

		private static readonly JsonSerializerOptions s_wireJson = RealtimeJson.Create();

		// Realtime:history_size, the number of channel messages replayed on join
		private static int HistorySize
		{
			get
			{
				int configured = Program.g_Config?.GetSection("Realtime").GetValue("history_size", DefaultHistorySize) ?? DefaultHistorySize;
				return Math.Clamp(configured, 1, Database.Chat.MaximumPageSize);
			}
		}

		public async Task<Result<Empty>> MarkRead(MarkReadRequest request)
		{
			if (!TryParseChannel(request.ChannelId, out string kind, out Int64 targetID))
			{
				return Result.Invalid("channel_id");
			}

			string conversation = kind == "dm" ? Database.Chat.DirectConversationKey(targetID) : Database.Chat.GroupConversationKey(targetID);
			return Result.Success();
		}

		private async Task SendChannelHistoryAsync(Int64 channelID)
		{
			Database.ChatPage page;
			Dictionary<long, (string Name, int Tag)> names;
		}

		private async Task SendLobbyHistoryAsync(Lobby lobby)
		{
			Database.ChatPage page;
			Dictionary<long, (string Name, int Tag)> names;
		}

		private async Task SendHistoryEventsAsync(string channel, Database.ChatPage page, IReadOnlyDictionary<long, (string Name, int Tag)> names)
		{
			List<Message> chunk = new();
			int size = 0;

			// every event of one replay carries the same has_more, it tells whether older messages exist before the replay
			await Clients.Caller.ChannelHistory(new ChannelHistoryEvent { ChannelId = channel, Messages = chunk, HasMore = page.HasMore });
		}

		// Sent after Friends. Direct conversations with non-friends or blocked users are left out unless one side is staff; group messages of blocked members are left out.
		private async Task SendConversationsSnapshotAsync(UserSession session)
		{
			Int64 me = session.m_UserID;
			List<Database.DirectConversation> direct;
			Dictionary<long, DateTime> friendsSince;
			HashSet<long> blocked;
			List<Database.GroupInfo> groups;
			List<Database.GroupConversation> groupConversations;
			Dictionary<long, (string Name, int Tag)> names;
		}

		// Users the viewer blocked and users who blocked the viewer, read from the database so offline users count too
		internal static async Task<HashSet<long>> BlockedEitherWayAsync(AppDbContext db, Int64 userID)
		{
			List<long> ids = await db.Blocks.AsNoTracking()
				.Where(b => b.UserId == userID || b.BlockedUserId == userID)
				.Select(b => b.UserId == userID ? b.BlockedUserId : b.UserId)
				.ToListAsync();
			return ids.ToHashSet();
		}

		// Live names of online users, stored names of the others
		internal static async Task<Dictionary<long, (string Name, int Tag)>> NamesAsync(AppDbContext db, IEnumerable<long> userIDs)
		{
			Dictionary<long, (string Name, int Tag)> names = new();
			List<long> offline = new();
			foreach (long userID in userIDs.Distinct())
			{
				SharedUserData? live = WebSocketManager.GetSharedDataForUser(userID);
				if (live != null)
				{
					names[userID] = (live.m_strDisplayName, live.m_NameTag);
				}
				else
				{
					offline.Add(userID);
				}
			}
			return names;
		}

		// The wire channel id of a stored row, a direct message is dm:<the other user> for either party
		internal static string ConversationIDOf(ChatMessage row, Int64 viewer)
		{
			return row.Kind switch
			{
				ChatMessageKinds.Channel => Database.Chat.ChannelConversationKey(row.ChannelID ?? -1),
				ChatMessageKinds.Lobby => RealtimeGroups.Lobby(row.LobbyID ?? -1),
				ChatMessageKinds.Group => Database.Chat.GroupConversationKey(row.GroupID ?? -1),
				ChatMessageKinds.Match => Database.Chat.MatchConversationKey(row.MatchID ?? -1),
				_ => Database.Chat.DirectConversationKey(row.SenderID == viewer ? row.RecipientID ?? -1 : row.SenderID)
			};
		}

		private static MessageType WireType(string stored) => stored switch
		{
			ChatMessageTypes.Action => MessageType.Action,
			ChatMessageTypes.Announcement => MessageType.Announcement,
			_ => MessageType.Chat
		};

		private static string StoredType(MessageType type) => type switch
		{
			MessageType.Action => ChatMessageTypes.Action,
			MessageType.Announcement => ChatMessageTypes.Announcement,
			_ => ChatMessageTypes.Chat
		};

		// Message ids are positive decimal strings
		internal static bool TryParseMessageID(string? text, out Int64 id)
		{
			return Int64.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;
		}
	}
}
