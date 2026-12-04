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

	// A role grant or revoke moves players in and out of the staff groups the role is linked to, on the reconcile tick that reads it
	public static class StaffGroupAudience
	{

		// Called by StaffRoles.Reload after it swaps the role maps. Each copy sends to its own connections only.
		public static async Task PublishChangesAsync(AppDbContext db, IReadOnlyDictionary<long, HashSet<string>> previousRoles, IReadOnlyDictionary<long, HashSet<string>> nextRoles)
		{
		}
	}
}
