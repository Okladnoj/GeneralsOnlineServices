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


namespace GenOnlineService
{
	// Live state of one lobby: captured under the lobby gate on the owner, restored on the copy that takes over
	public partial class Lobby
	{
		private int m_LiveDirty = 1;
		private int m_LiveRemoved;

		// Set while a planned handover gives this lobby to another copy, the tick then writes nothing of it
		private int m_MovingAway;

		internal bool IsMovingAway => Volatile.Read(ref m_MovingAway) != 0;

		// A quick match start or abort that decided under the gate holds the lobby, a forced move waits for it
		private int m_StartReservations;

		internal Task<bool> TryReserveForStartAsync() => RunExclusiveAsync(() =>
		{
			if (IsMovingAway)
			{
				return Task.FromResult(false);
			}
			Interlocked.Increment(ref m_StartReservations);
			return Task.FromResult(true);
		});

		internal void ReleaseStartReservation() => Interlocked.Decrement(ref m_StartReservations);

		// A countdown restored from another copy runs to its deadline without the mesh watch, the members reconnect meanwhile
		private bool m_RestoredCountdown;

		private void MarkLiveDirty() => Volatile.Write(ref m_LiveDirty, 1);

		// Process counters start at a time based value, so a check or probe id of an earlier copy never matches one of this copy
		private static Int64 ProcessCounterStart() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000;

		// a changed lobby, a new generation or the refresh interval captures the state under the gate and queues it outside, only when it differs
		private async Task PublishLiveStateAsync()
		{

			long now = Environment.TickCount64;
			bool dirty = Interlocked.Exchange(ref m_LiveDirty, 0) != 0;
		}

		internal void PublishLiveRemoval()
		{
		}
	}
}
