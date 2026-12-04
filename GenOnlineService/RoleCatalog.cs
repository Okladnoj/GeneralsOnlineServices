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


namespace GenOnlineService
{
	public sealed record RoleDefinition(string Name, string DisplayName, string? Color, string? Description, int Position, bool BuiltIn, IReadOnlySet<string> Permissions, string? Tag = null);

	public sealed class RoleCatalog
	{
		public const string Moderator = "moderator";
		public const string Admin = "admin";
		public const string Owner = "owner";
		public const string Caster = "caster";

		public const string Everyone = "everyone";

		// The built-in positions leave room between them for custom roles. A role's position is its rank in the moderation rules.
		public const int ModeratorPosition = 1000;
		public const int AdminPosition = 2000;
		public const int OwnerPosition = 3000;
		public const int CasterPosition = 500;
		public const int EveryonePosition = 0;

		private static readonly string[] s_moderatorPermissions =
		{
			Permissions.ModerationKick,
			Permissions.ModerationMute,
			Permissions.ModerationRename,
			Permissions.ChatDeleteAny,
			Permissions.ChatMessageAnyone,
			Permissions.ChatObserverEveryone,
			Permissions.ClansCreate
		};

		public IReadOnlyDictionary<string, RoleDefinition> Roles { get; }

		private const string StaffTag = "★★GO STAFF★★";
		private const string StaffColor = "#f5c542";

		public static IReadOnlyList<RoleDefinition> BuiltInDefinitions { get; } = new[]
		{
			new RoleDefinition(Owner, "Owner", StaffColor, "Everything an admin may do, and the only role above admin. Granted with the roles command only.", OwnerPosition, true, new HashSet<string>(Permissions.Human, StringComparer.Ordinal), StaffTag),
			new RoleDefinition(Admin, "Admin", StaffColor, "Every staff permission. Manages moderators, casters and custom roles below it.", AdminPosition, true, new HashSet<string>(Permissions.Human, StringComparer.Ordinal), StaffTag),
			new RoleDefinition(Moderator, "Moderator", "#4aa3ff", "Kicks, mutes and renames players and deletes chat messages.", ModeratorPosition, true, new HashSet<string>(s_moderatorPermissions, StringComparer.Ordinal), "MOD"),
			new RoleDefinition(Caster, "Caster", null, "No rank. Chats to everyone as an observer and switches on client features through Features:roles.", CasterPosition, true, new HashSet<string>([Permissions.ChatObserverEveryone], StringComparer.Ordinal)),
			new RoleDefinition(Everyone, "Everyone", null, "The baseline of every player. Holds no permission unless an owner adds one.", EveryonePosition, true, new HashSet<string>(StringComparer.Ordinal))
		};

		public IReadOnlyList<RoleDefinition> Assignable => Roles.Values.Where(r => r.Name != Everyone).OrderByDescending(r => r.Position).ToList();

		public bool IsKnown(string role) => role != Everyone && Roles.ContainsKey(role);

		public bool IsStaff(string role) => IsKnown(role) && Permissions.AnyStaff(Roles[role].Permissions);

		public int RankOf(IEnumerable<string> roles)
		{
			int rank = 0;
			foreach (string role in roles.Where(IsStaff))
			{
				rank = Math.Max(rank, Roles[role].Position);
			}
			return rank;
		}

		public int PositionOf(IEnumerable<string> roles)
		{
			int position = 0;
			foreach (string role in roles.Where(IsKnown))
			{
				position = Math.Max(position, Roles[role].Position);
			}
			return position;
		}
	}
}
