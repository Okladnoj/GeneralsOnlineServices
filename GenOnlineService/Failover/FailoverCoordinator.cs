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
	public enum FailoverRole
	{
		Standby,
		Active,
		HandingOver,
		Draining,
		Target,
	}

	public sealed class FailoverCoordinator
	{
		private readonly Func<long> m_clock;

		private int m_role = (int)FailoverRole.Standby;
		private long m_deadline;
		private long m_targetDeadline;
		public FailoverRole Role => (FailoverRole)Volatile.Read(ref m_role);

		private bool HoldsLease => m_clock() < Interlocked.Read(ref m_deadline);

		private bool TargetValid => m_clock() < Interlocked.Read(ref m_targetDeadline);

		// Ready on the holder until its own deadline, also while the handover waits for its target, and on the target during the overlap
		public bool IsReady => Role switch
		{
			FailoverRole.Active or FailoverRole.HandingOver => HoldsLease,
			FailoverRole.Target => TargetValid,
			_ => false
		};

		public bool IsFenced => Role switch
		{
			FailoverRole.Active or FailoverRole.HandingOver or FailoverRole.Draining => !HoldsLease,
			FailoverRole.Target => !TargetValid,
			_ => true
		};
	}
}
