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
using Xunit;

namespace GenOnlineService.Tests;

// The hourly retention purge of devices and session events (Privacy Policy: device ids 90 days after last seen, or for as
// long as a ban on the account lasts; connection records 90 days)
public class RetentionPurgeTests
{
	private static Device NewDevice(long userID, byte marker, DateTime lastSeen) => new()
	{
		UserID = userID,
		Kind = "machine_id",
		ValueHmac = Enumerable.Repeat(marker, Device.ValueHmacLength).ToArray(),
		FirstSeenAt = lastSeen.AddDays(-1),
		LastSeenAt = lastSeen,
	};
}
