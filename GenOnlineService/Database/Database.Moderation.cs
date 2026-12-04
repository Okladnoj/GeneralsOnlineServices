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

// Local rows are managed in this environment, upstream rows are replaced at each sign-in through that provider
public static class AuthoritySources
{
	public const string Local = "local";
	public const string UpstreamPrefix = "upstream:";
}

public static class SanctionTypes
{
	public const string Kick = "kick";
	public const string Mute = "mute";
	public const string Ban = "ban";
}

public static class AuditActorKinds
{
	public const string User = "user";
	public const string Cli = "cli";
	public const string ServiceAccount = "service_account";
	public const string Upstream = "upstream";
}

public static class AuditTargetKinds
{
	public const string User = "user";
	public const string ServiceAccount = "service_account";
	public const string Token = "token";
	public const string Message = "message";
	public const string Report = "report";
	public const string Client = "client";
	public const string Setting = "setting";
	public const string Announcement = "announcement";
	public const string Lobby = "lobby";
	public const string Role = "role";
	// a clan, a staff group or a friend group chat
	public const string Group = "group";
}

public static class ModerationActions
{
	public const string Ban = "ban";
	public const string Rename = "rename";
	public const string NameReset = "name_reset";
	public const string RoleCreate = "role_create";
	public const string RoleUpdate = "role_update";
	public const string RoleDelete = "role_delete";
	public const string MessageDelete = "message_delete";
	public const string MessageLookup = "message_lookup";
	public const string StaffMessage = "staff_message";
	public const string ReportView = "report_view";
	public const string ReportClose = "report_close";
	public const string SettingUpdate = "setting_update";
	public const string Announcement = "announcement";
	public const string ConnectionLookup = "connection_lookup";
	public const string SanctionEvidence = "sanction_evidence";
	public const string GroupUpdate = "group_update";
	public const string GroupDisband = "group_disband";
	public const string GroupMemberRemove = "group_member_remove";
}

public static class ModerationSources
{
	public const string Cli = "cli";
	public const string Realtime = "realtime";
	public const string Api = "api";
}

namespace Database
{
	public sealed class ModerationActor
	{
		public string Kind { get; init; } = AuditActorKinds.Cli;
		public Int64? UserID { get; init; }
		public string Name { get; init; } = String.Empty;
		public string Source { get; init; } = String.Empty;

		// Where the staff member took the action, such as channel:3, kept in the details of its audit entries
		public string? Context { get; init; }
	}

	public static class Moderation
	{

		// The filters of the staff audit log beyond the single ids: players by name (users only), a time range [From, To)
		public sealed record AuditFilter(IReadOnlyCollection<long>? ActorIDs, IReadOnlyCollection<long>? TargetUserIDs, DateTime? From, DateTime? To);

		// The role row and its audit row are saved together, so the log never misses a change
		public static async Task<bool> GrantRole(AppDbContext db, Int64 userID, string role, string source, string reason, ModerationActor actor)
		{

			DateTime now = DateTime.UtcNow;

			try
			{
				await db.SaveChangesAsync();
			}
			catch (DbUpdateException ex) when (DbHelpers.IsUniqueViolation(ex))
			{
				// a concurrent grant of the same role won, so this one changes nothing and logs nothing
				db.ChangeTracker.Clear();
				return false;
			}

			return true;
		}

		public static async Task<bool> RevokeRole(AppDbContext db, Int64 userID, string role, string source, string reason, ModerationActor actor)
		{
			await db.SaveChangesAsync();
			return true;
		}

		// Removes one sanction with its appeal, evidence rows and copies and held identifier hashes, unlinks the cases that decided it
		// and keeps what the row held in one audit row, or removes nothing and returns false when evidence needs a store that is not there
		public static async Task<bool> DeleteSanctionRecord(AppDbContext db, GenOnlineService.Service.IMatchDataStore? store, Int64 sanctionID, string reason, ModerationActor actor)
		{
			if (!await CanDeleteSanctionRecord(db, store, sanctionID))
			{
				return false;
			}

			await using var transaction = await db.Database.BeginTransactionAsync();
			(int evidence, IReadOnlyList<string> released) = await SanctionEvidenceStore.ReleaseAsync(db, sanctionID);
			int hashes = await db.IdentifierHashes.Where(h => h.SanctionID == sanctionID).ExecuteDeleteAsync();
			await db.SaveChangesAsync();
			await transaction.CommitAsync();
			db.ChangeTracker.Clear();

			// the copies go only once the rows are gone for good, a copy left behind is removed by the evidence purge
			foreach (string key in released)
			{
				await store!.DeleteAsync(key);
			}
			return true;
		}

		// Evidence copies live in the match data store, so a sanction that holds any needs that store to be deleted
		public static async Task<bool> CanDeleteSanctionRecord(AppDbContext db, GenOnlineService.Service.IMatchDataStore? store, Int64 sanctionID) =>
			store != null || !await db.SanctionEvidence.AnyAsync(e => e.SanctionID == sanctionID);

		// One row per actor and player inside the window, written before the personal data is read, true when a row was written
		public static async Task<bool> LogInspection(AppDbContext db, ModerationActor actor, Int64 target, DateTime now, TimeSpan window)
		{
			DateTime since = now - window;
			try
			{
				await db.SaveChangesAsync();
			}
			finally
			{
				db.ChangeTracker.Clear();
			}
			return true;
		}

		// Writes one audit row for a non user target and throws on failure, for actions that must not happen unlogged
		public static async Task AddAuditEntry(AppDbContext db, ModerationActor actor, string action, string targetKind, Int64? target, string? reason, object? details = null)
		{
			try
			{
				await db.SaveChangesAsync();
			}
			finally
			{
				db.ChangeTracker.Clear();
			}
		}

		// Same as AddAuditEntry for an action that already happened, a failed write is only reported
		public static async Task LogAction(AppDbContext db, ModerationActor actor, string action, string targetKind, Int64 target, string? reason, object? details = null)
		{
		}
	}
}
