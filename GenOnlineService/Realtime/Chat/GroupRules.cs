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
	// The rules of groups as pure functions, so they are tested without a database
	public static class GroupRules
	{
		public const int DefaultClanMaxMembers = 25;

		// A staff group has no player limit worth a setting, its audience is the role holders
		public const int StaffGroupMaxMembers = 100;

		// Groups:clan_max_members, the default size limit of a new clan
		public static int ClanMaxMembers => Math.Clamp(Setting("clan_max_members", DefaultClanMaxMembers), 2, 1000);

		private static int Setting(string key, int fallback) => Program.g_Config?.GetSection("Groups").GetValue(key, fallback) ?? fallback;

		// The owner kicks officers and members, an officer kicks members only, nobody kicks the owner
		public static bool CanKick(GroupRank actor, GroupRank target) => actor switch
		{
			GroupRank.Owner => target != GroupRank.Owner,
			GroupRank.Officer => target == GroupRank.Member,
			_ => false
		};

		// Which refusal an actor who may not kick gets: an officer or member needs the owner to act on an officer, a plain member is not an officer at all
		public static Failure KickRefusal(GroupRank actor) => Result.Fail(actor == GroupRank.Member ? ErrorCodes.GroupNotOfficer : ErrorCodes.GroupNotOwner);

		// The oldest officer, else the oldest member; rows are in join order by their id
		public static long? NextOwner(IEnumerable<(long UserID, GroupRank Rank, long RowID)> remaining)
		{
			var rows = remaining.Where(r => r.Rank != GroupRank.Owner).OrderByDescending(r => r.Rank).ThenBy(r => r.RowID).ToList();
			return rows.Count == 0 ? null : rows[0].UserID;
		}

		public static int DefaultMemberLimit(GroupKind kind) => kind switch
		{
			GroupKind.Clan => ClanMaxMembers,
			GroupKind.Staff => StaffGroupMaxMembers,
			_ => RealtimeHub.GroupMaxMembers
		};

		public static int MemberLimitOf(ChatGroup group) => group.MemberLimit ?? DefaultMemberLimit(group.Kind);
	}
}
