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

// Stored as numbers: chat is the friend group chat that existed first
public enum GroupKind : short
{
	Chat = 0,
	Clan = 1,
	Staff = 2
}

// A member has none of the management rights, an officer invites and kicks members, the owner does the rest
public enum GroupRank : short
{
	Member = 0,
	Officer = 1,
	Owner = 2
}

namespace Database
{
	public static class GroupStore
	{
		public const int TagMaxLength = 5;
		public const int TagKeyMaxLength = 16;
		public const int DescriptionMaxLength = 140;

		// Locks the group row until the transaction ends, so changes of its members and owner from every service copy run one at a time
		internal static async Task<ChatGroup?> LockGroup(AppDbContext db, long groupId, CancellationToken cancellationToken = default)
		{
			List<ChatGroup> rows = await db.ChatGroups.FromSqlRaw("SELECT * FROM chat_groups WHERE id = {0} FOR UPDATE", groupId).AsNoTracking().ToListAsync(cancellationToken);
			return rows.FirstOrDefault();
		}
	}
}
