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

using GenOnlineService.Failover;

// The queue as live state: written after every matchmaking tick, restored as tickets that wait for their players to reconnect
static partial class MatchmakingManager
{

	// Set while a planned handover captures and hands the queue over, so no match forms from a ticket that is moving
	internal static volatile bool HoldFormation;

	// Only the copy that owns the queue forms matches, always true without live state
	internal static bool FormsMatches => !HoldFormation && (!RealtimeLiveState.Enabled || RealtimeLiveState.Owns(LiveKeys.Queue));

	// The tick seam: the queue is written when it differs from what was written last or every entity must be written again
	internal static void PublishLiveState()
	{
		long now = Environment.TickCount64;
	}

	public partial class MatchmakingBucket
	{
	}
}
