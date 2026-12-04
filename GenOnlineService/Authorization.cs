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
	// Code checks these permissions, never role names, so a new role only changes the mapping below
	public static class Permissions
	{
		public const string ModerationKick = "moderation.kick";
		public const string ModerationBan = "moderation.ban";
		public const string ModerationMute = "moderation.mute";
		public const string ModerationRename = "moderation.rename";
		public const string ChatDeleteAny = "chat.delete_any";
		public const string ChatLogs = "chat.logs";
		public const string ChatMessageAnyone = "chat.message_anyone";
		public const string ChatStaffBadge = "chat.staff_badge";
		public const string ChatObserverEveryone = "chat.observer_everyone";
		public const string NamesProtected = "names.protected";
		public const string NamesUnrestricted = "names.unrestricted";
		public const string SocialUnblockable = "social.unblockable";
		public const string RolesManage = "roles.manage";
		public const string ServerStats = "server.stats";
		public const string AnnouncementsSend = "announcements.send";
		public const string TokensManage = "tokens.manage";
		public const string AuditRead = "audit.read";
		public const string SettingsManage = "settings.manage";
		public const string FlagsManage = "flags.manage";
		public const string PlaylistsManage = "playlists.manage";
		public const string LaddersManage = "ladders.manage";
		public const string ChannelsManage = "channels.manage";
		public const string BroadcastsManage = "broadcasts.manage";

		// Staff groups, their linked roles, member limits, and renaming, retagging or disbanding any clan
		public const string GroupsManage = "groups.manage";

		// Picking a clan tag the reserved list refuses
		public const string ClansTagsUnrestricted = "clans.tags_unrestricted";
		public const string ClansCreate = "clans.create";

		public const string AnticheatReview = "anticheat.review";

		public const string PlayersInspect = "players.inspect";

		public const string AccountsSupport = "accounts.support";

		public const string TextRulesManage = "textrules.manage";

		public const string RulesManage = "rules.manage";

		public const string AppealsReview = "appeals.review";

		// A real delete, which only owner and admin hold, where lifting a sanction or archiving a rule keeps the row
		public const string SanctionsDelete = "sanctions.delete";
		public const string RulesDelete = "rules.delete";
		public const string PartnersDelete = "partners.delete";

		// What the game's local API allows, held by players and never a mark of staff
		public const string LocalApiPrefix = "local_api.";
		public const string LocalApiMatch = "local_api.match";
		public const string LocalApiStats = "local_api.stats";
		public const string LocalApiEvents = "local_api.events";
		public const string LocalApiInterest = "local_api.interest";
		public const string LocalApiCameraRead = "local_api.camera.read";
		public const string LocalApiChatRead = "local_api.chat.read";
		public const string LocalApiChatSend = "local_api.chat.send";
		public const string LocalApiQuery = "local_api.query";
		public const string LocalApiCameraControl = "local_api.camera.control";
		public const string LocalApiReplayControl = "local_api.replay.control";
		public const string LocalApiObserve = "local_api.observe";
		public const string LocalApiLobbyRead = "local_api.lobby.read";
		public const string LocalApiLobbyControl = "local_api.lobby.control";

		// Machine permissions are held only by service accounts, never by a staff role
		public const string UsersRevoke = "users.revoke";
		public const string OpsDatabase = "ops.database";
		public const string MatchHistoryRead = "match_history.read";
		public const string LobbiesRead = "lobbies.read";

		// Held by the user account a bot runner signs in with, never by a staff role
		public const string BotsRun = "bots.run";

		public static readonly IReadOnlySet<string> Human = new HashSet<string>(StringComparer.Ordinal)
		{
			ModerationKick, ModerationBan, ModerationMute, ModerationRename, ChatDeleteAny, ChatLogs, ChatMessageAnyone, ChatStaffBadge, ChatObserverEveryone, NamesProtected, NamesUnrestricted, SocialUnblockable, RolesManage, ServerStats, AnnouncementsSend, TokensManage, AuditRead, SettingsManage, AnticheatReview, PlayersInspect, AccountsSupport, TextRulesManage, RulesManage, AppealsReview, SanctionsDelete, RulesDelete, PartnersDelete, FlagsManage, PlaylistsManage, LaddersManage, ChannelsManage, BroadcastsManage, GroupsManage, ClansTagsUnrestricted, ClansCreate,
			LocalApiMatch, LocalApiStats, LocalApiEvents, LocalApiInterest, LocalApiCameraRead, LocalApiChatRead, LocalApiChatSend, LocalApiQuery, LocalApiCameraControl, LocalApiReplayControl, LocalApiObserve, LocalApiLobbyRead, LocalApiLobbyControl
		};

		public static readonly IReadOnlySet<string> Machine = new HashSet<string>(StringComparer.Ordinal)
		{
			UsersRevoke, OpsDatabase, MatchHistoryRead, LobbiesRead
		};

		// Permissions a custom role may carry although no built-in role does
		public static readonly IReadOnlySet<string> Bot = new HashSet<string>(StringComparer.Ordinal)
		{
			BotsRun
		};

		// Privileged permissions act on any user's account and are granted and minted only through the CLI on the host
		public static readonly IReadOnlySet<string> Privileged = new HashSet<string>(StringComparer.Ordinal)
		{
			UsersRevoke, OpsDatabase
		};

		// Human permissions that act only through the staff pages, so no service account is ever granted them
		public static readonly IReadOnlySet<string> StaffOnly = new HashSet<string>(StringComparer.Ordinal)
		{
			AccountsSupport
		};

		public static IEnumerable<string> All => Human.Concat(Machine).Concat(Bot);

		public static bool IsLocalApi(string permission) => permission.StartsWith(LocalApiPrefix, StringComparison.Ordinal);

		// These permissions only switch on a client feature, so holding them alone never makes a user staff or gives rank
		public static bool ConfersNoStaff(string permission) => IsLocalApi(permission) || permission == ChatObserverEveryone || permission == ClansCreate || permission == BotsRun;

		public static bool AnyStaff(IEnumerable<string> permissions) => permissions.Any(p => !ConfersNoStaff(p));

		public static bool IsKnown(string permission) => Human.Contains(permission) || Machine.Contains(permission) || Bot.Contains(permission);

		public static bool IsMachine(string permission) => Machine.Contains(permission);

		public static bool IsPrivileged(string permission) => Privileged.Contains(permission);

		public static bool IsStaffOnly(string permission) => StaffOnly.Contains(permission);
	}

	// The in-memory copy is reloaded on the reconcile tick, so a change made in the database applies without a restart
	public static class StaffRoles
	{

		// Staff rank decides who may moderate whom, it is the position of the highest role that carries a permission,
		// and a player without such a role ranks 0
		public const int AdminRank = RoleCatalog.AdminPosition;
		public const int OwnerRank = RoleCatalog.OwnerPosition;

		public static async Task Reload(AppDbContext db)
		{
		}
	}

	// The audit actor of an HTTP caller: a session or a user's token acts as that user, a service account token as that account
	public static class CallerActors
	{
	}

	public static class PermissionPolicies
	{
		public const string Prefix = "perm:";

		public static string For(string permission) => Prefix + permission;
	}

	// Identities created by the API token scheme use this authentication type and carry their permissions as claims
	public static class TokenPrincipal
	{
		public const string AuthenticationType = "gopat";
		public const string PermissionClaim = "go_permission";
	}
}
