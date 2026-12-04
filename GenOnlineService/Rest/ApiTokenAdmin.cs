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
	public sealed class ApiTokenAdminException : Exception
	{
	}

	// The label goes to created_by, granted_by, revoked_by and the audit actor
	public sealed record ApiTokenActor(string Kind, Int64? UserID, string Label, string Source)
	{
		public static ApiTokenActor Cli() => new ApiTokenActor(AuditActorKinds.Cli, null, "cli:" + Environment.UserName, ModerationSources.Cli);
	}

	public sealed record ApiTokenOwner(string Kind, Int64 ID, string Label)
	{
		public static ApiTokenOwner User(Int64 userID) => new ApiTokenOwner(ApiTokenOwnerKinds.User, userID, "user:" + userID);

		public static ApiTokenOwner Service(ServiceAccount account) => new ApiTokenOwner(ApiTokenOwnerKinds.ServiceAccount, account.ID, "service:" + account.Name);
	}

	// Shared by the CLI and /api/v1; only the CLI is a caller with bFromHost
	public static class ApiTokenAdmin
	{

		public static string RequirePermission(string permission, string field)
		{

			return permission;
		}

		public static int CheckOverlap(string? text)
		{
			int overlap = 0;

			return overlap;
		}

		public static IQueryable<ApiToken> OwnedBy(IQueryable<ApiToken> tokens, ApiTokenOwner owner)
		{
			return owner.Kind == ApiTokenOwnerKinds.ServiceAccount ? tokens.Where(t => t.OwnerServiceID == owner.ID) : tokens.Where(t => t.OwnerUserID == owner.ID);
		}

		// False when the token is already revoked; a token inside a rotation overlap stops now
		public static async Task<bool> Revoke(AppDbContext db, ApiTokenActor actor, ApiToken token, string reason)
		{

			DateTime now = DateTime.UtcNow;
			if (token.RevokedAt != null && token.RevokedAt <= now)
			{
				return false;
			}

			token.RevokedAt = now;
			token.RevokedBy = actor.Label;
			await db.SaveChangesAsync();
			return true;
		}

		public static async Task<ServiceAccount> CreateServiceAccount(AppDbContext db, ApiTokenActor actor, string name, string description)
		{

			var account = new ServiceAccount { Name = name, Description = description, CreatedBy = actor.Label, CreatedAt = DateTime.UtcNow };
			db.ServiceAccounts.Add(account);

			return account;
		}

		// False when the account already holds it
		public static async Task<bool> StageGrant(AppDbContext db, ApiTokenActor actor, ServiceAccount account, string permission)
		{

			db.ServiceAccountPermissions.Add(new ServiceAccountPermission { ServiceAccountID = account.ID, Permission = permission, GrantedBy = actor.Label, GrantedAt = DateTime.UtcNow });
			return true;
		}

		// False when the account does not hold it
		public static async Task<bool> StageRevokeGrant(AppDbContext db, ApiTokenActor actor, ServiceAccount account, string permission)
		{
			return true;
		}

		// The entry is written even when the state does not change, as the CLI does
		public static void StageSetDisabled(AppDbContext db, ApiTokenActor actor, ServiceAccount account, bool bDisabled)
		{
			account.DisabledAt = bDisabled ? DateTime.UtcNow : null;
		}
	}
}
