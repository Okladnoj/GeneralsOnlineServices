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


namespace GenOnlineService.Rest
{
	// The failover lease as "realtime status" prints it: holder and standby are null for none, expires_in_ms is null once expired
	public sealed record StaffRealtimeLease
	{
		public string? Holder { get; init; }
		public long Epoch { get; init; }
		public long? ExpiresInMs { get; init; }
		public string? Standby { get; init; }
		public bool HandoverRequested { get; init; }

		// now is the database time; a standby counts while its own lease runs
		public static StaffRealtimeLease Of(RealtimeLease lease, DateTime now) => new StaffRealtimeLease
		{
			Holder = lease.Holder.Length == 0 ? null : lease.Holder,
			Epoch = lease.Epoch,
			ExpiresInMs = lease.ExpiresAt > now ? (long)Math.Round((lease.ExpiresAt - now).TotalMilliseconds, MidpointRounding.AwayFromZero) : null,
			Standby = lease.Standby != null && lease.StandbyExpiresAt > now ? lease.Standby : null,
			HandoverRequested = lease.HandoverRequestedAt != null
		};
	}
}
