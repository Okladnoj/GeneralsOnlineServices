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
	// Who a group's chat reaches: the explicit members, and for a staff group also every holder of a linked role
	public static class GroupAudience
	{

		public static bool Contains(Database.GroupInfo group, long userId, IReadOnlyCollection<string> userRoles)
		{
			return group.MemberIDs.Contains(userId) || (group.Group.Kind == GroupKind.Staff && userRoles.Any(group.LinkedRoles.Contains));
		}

		public static bool Contains(Database.GroupInfo group, long userId) => Contains(group, userId, StaffRoles.RolesOf(userId));
	}
}
