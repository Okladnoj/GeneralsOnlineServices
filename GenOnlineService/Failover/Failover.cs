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


namespace GenOnlineService.Failover
{
	public sealed class FailoverSettings
	{
		public int LeaseMs { get; init; } = 2500;
		public int HandoverLimitS { get; init; } = 120;

		// The pause between the target confirming and the first batch, so the proxy health check (every second) already sends reconnects to the target
		public int SwitchDelayMs { get; init; } = 1000;

		// The longest a handover runs: the drain limit, the bounded statements, the wait for the target and a cancel, the switch delay, the queue move
		// and the forced lobby moves at the limit (each waits up to two lease periods for the target, ForcedMoveRounds rounds of them), and the last batch
		public int HandoverBudgetMs => HandoverLimitS * 1000 + LeaseMs * 3 + SwitchDelayMs + LeaseMs * 2 * (1 + ForcedMoveRounds) + 5000;
		public const int ForcedMoveRounds = 4;
	}

	// One id per process: the pod or host name plus a random suffix, so a restarted copy never reuses the lease of the old one
	public static class CopyIdentity
	{
	}

	public static class RealtimeFailover
	{
		private static FailoverCoordinator? s_current;

		public static bool Serving => Volatile.Read(ref s_current)?.IsReady ?? true;

		public static FailoverCoordinator? Current => Volatile.Read(ref s_current);

		public static bool Fenced => Volatile.Read(ref s_current)?.IsFenced ?? false;

		public const string StandbyWhat = "standby";

		public static void SwitchSoon(UserSession session)
		{
		}
	}
}
