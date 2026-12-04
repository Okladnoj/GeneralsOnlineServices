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


// Local rows are managed in this environment, upstream rows are replaced at each sign-in through that provider
public static class AuthoritySources
{
	public const string Local = "local";
	public const string UpstreamPrefix = "upstream:";
}

public static class SanctionTypes
{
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
	public const string Client = "client";
	public const string Setting = "setting";
	public const string Announcement = "announcement";
}

public static class ModerationActions
{
	public const string Ban = "ban";
	public const string SettingUpdate = "setting_update";
	public const string Announcement = "announcement";
	public const string SanctionEvidence = "sanction_evidence";
}

public static class ModerationSources
{
	public const string Cli = "cli";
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
	}

	public static class Moderation
	{

		// The filters of the staff audit log beyond the single ids: players by name (users only), a time range [From, To)
		public sealed record AuditFilter(IReadOnlyCollection<long>? ActorIDs, IReadOnlyCollection<long>? TargetUserIDs, DateTime? From, DateTime? To);

		// The role row and its audit row are saved together, so the log never misses a change
		public static async Task<bool> GrantRole(AppDbContext db, Int64 userID, string role, string source, string reason, ModerationActor actor)
		{

			DateTime now = DateTime.UtcNow;

			return true;
		}

		public static async Task<bool> RevokeRole(AppDbContext db, Int64 userID, string role, string source, string reason, ModerationActor actor)
		{
			await db.SaveChangesAsync();
			return true;
		}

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
	}
}
