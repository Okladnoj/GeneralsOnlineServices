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

namespace GenOnlineService.Realtime
{
	internal enum MentionPresence { Outside, InChannel }

	// MentionCreate: a channel message that mentions an online user with no connection in that channel
	internal static class MentionNotices
	{
		internal static MentionThrottle Throttle { get; } = new MentionThrottle(TimeProvider.System);

		// In mention order: online, outside the channel, not blocked either way with the author, admitted by the throttle. Every mentioned user
		// outside the channel spends the author's budget, notified or not.
		public static long[] Recipients(long author, long channelID, IReadOnlyList<long> mentions, Func<long, MentionPresence> presenceOf, IReadOnlySet<long> blocked, MentionThrottle throttle)
		{
			List<long> recipients = new();
			HashSet<long> seen = new();
			return recipients.ToArray();
		}

		// Through user:<id>, so every connection of each recipient gets it
		public static async Task SendAsync(Message message, IEnumerable<long> recipients, Func<long, IRealtimeClient> userOf)
		{
			MentionCreateEvent notice = new MentionCreateEvent { ChannelId = message.ChannelId, Message = message };
			foreach (long userID in recipients)
			{
				await userOf(userID).MentionCreate(notice);
			}
		}
	}

	// At most one MentionCreate per user per channel per 30 s and at most 5 outsider mentions per author per minute. Every outsider
	// mention spends the author's budget whether or not a notice goes out; only a sent notice starts the recipient's window.
	internal sealed class MentionThrottle
	{

		public MentionThrottle(TimeProvider clock)
		{
		}
	}
}
