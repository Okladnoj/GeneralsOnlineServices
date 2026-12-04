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

using GenOnlineService.Api;
using GenOnlineService.OpenApi;
using GenOnlineService.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GenOnlineService.Rest
{
	// Privileged grants and tokens stay CLI only. Every route also takes the staff pages' sign-in cookie
	[Authorize(Policy = PermissionPolicies.Prefix + Permissions.TokensManage)]
	public sealed class ServiceAccountsController : ApiTokenAdminControllerBase
	{
		public ServiceAccountsController(IDbContextFactory<AppDbContext> dbFactory, IConfiguration configuration) : base(dbFactory, configuration)
		{
		}

		private static Task<ApiToken?> FindAccountToken(AppDbContext db, long accountID, long tokenID)
		{
			return db.ApiTokens.AsTracking().FirstOrDefaultAsync(t => t.ID == tokenID && t.OwnerServiceID == accountID);
		}

		private readonly record struct TokenSummary(int Active, DateTime? LastUsedAt);

		// The active tokens and the latest token use of each account, counted as the active token limit counts them
		private static async Task<Dictionary<Int64, TokenSummary>> SummariesOf(AppDbContext db, List<Int64> accountIDs)
		{
			DateTime now = DateTime.UtcNow;
			var rows = await db.ApiTokens.AsNoTracking()
				.Where(t => t.OwnerServiceID != null && accountIDs.Contains(t.OwnerServiceID.Value))
				.Select(t => new { Owner = t.OwnerServiceID!.Value, t.ExpiresAt, t.RevokedAt, t.LastUsedAt })
				.ToListAsync();
			return rows.GroupBy(r => r.Owner).ToDictionary(g => g.Key, g => new TokenSummary(
				g.Count(r => r.ExpiresAt > now && (r.RevokedAt == null || r.RevokedAt > now)),
				g.Max(r => r.LastUsedAt)));
		}

		private static ServiceAccountInfo InfoOf(ServiceAccount account, IEnumerable<string> grants, TokenSummary tokens) => new ServiceAccountInfo
		{
			Id = account.ID,
			Name = account.Name,
			Description = String.IsNullOrEmpty(account.Description) ? null : account.Description,
			CreatedAt = account.CreatedAt,
			DisabledAt = account.DisabledAt,
			Permissions = grants.OrderBy(p => p, StringComparer.Ordinal).ToList(),
			ActiveTokens = tokens.Active,
			LastTokenUsedAt = tokens.LastUsedAt
		};
	}
}
