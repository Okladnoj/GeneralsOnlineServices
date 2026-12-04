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

	public static class StaffMatchActions
	{

		// A day (yyyy-MM-dd, the whole UTC day: from its start, or to its end) or an ISO 8601 time; a time without Z or an offset is UTC.
		// "to" the last day of the calendar has no next day to stop before, so it leaves the list open-ended. The audit log reads its range the same way.
		internal static (DateTime? Time, bool Valid) ReadTime(string? text, bool endOfDay)
		{
			if (text == null)
			{
				return (null, true);
			}
			return (null, false);
		}
	}
}
