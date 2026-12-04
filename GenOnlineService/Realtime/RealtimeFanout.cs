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
	public sealed class LocalChatGroups
	{

		public void Add(string connectionID, long userID, string group)
		{
		}

		public void Remove(string connectionID, string group)
		{
		}

		public void RemoveConnection(string connectionID)
		{
		}
	}

	// One ordered queue of pending chat writes per connection, so a connection that stops reading holds up only itself
	internal sealed class ConnectionOutboxes
	{

		// Past the limit the connection is aborted once and takes no more writes
		public bool Enqueue(string connectionID, Func<ValueTask> write, Action abort)
		{
			return false;
		}

		public void Remove(string connectionID)
		{
		}
	}

	// Carries channel and lobby chat on one Redis channel, every copy including the sender queues the writes in publish order
	internal sealed class ChatFanout
	{
	}

	// Channel and lobby chat with the Redis backplane: each copy filters its own recipients, so a block counts on every copy
	public static class RealtimeFanout
	{
		private static ChatFanout? s_fanout;

		public static bool IsShared => Volatile.Read(ref s_fanout) != null;
	}
}
