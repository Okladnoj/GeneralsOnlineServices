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
using GenOnlineService.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace GenOnlineService.Rest
{
	// Only a staff web session, never a gopat- token or a game client session
	[ApiController]
	[Authorize]
	public abstract class ApiTokenAdminControllerBase : ControllerBase
	{
		protected ApiTokenAdminControllerBase(IDbContextFactory<AppDbContext> dbFactory, IConfiguration configuration)
		{
			DbFactory = dbFactory;
			Settings = ApiTokenSettings.Read(configuration);
		}

		protected IDbContextFactory<AppDbContext> DbFactory { get; }

		protected ApiTokenSettings Settings { get; }

		protected string? QueryValue(string name) => Request.Query.TryGetValue(name, out var value) ? value.ToString() : null;

		protected static PersonalAccessTokenInfo InfoOf(ApiToken token) => new PersonalAccessTokenInfo
		{
			Id = token.ID,
			Name = token.Name,
			Scopes = ApiTokenFormat.ParseScopes(token.Scopes),
			CreatedAt = token.CreatedAt,
			ExpiresAt = token.ExpiresAt,
			LastUsedAt = token.LastUsedAt,
			LastUsedIp = token.LastUsedIP,
			RevokedAt = token.RevokedAt,
			TokenLast4 = token.TokenLast4,
			AllowedIps = AllowedIPsOf(token)
		};

		// The only answer that carries the secret
		protected static CreatedPersonalAccessToken CreatedOf(ApiToken token, string secret) => new CreatedPersonalAccessToken
		{
			Id = token.ID,
			Name = token.Name,
			Scopes = ApiTokenFormat.ParseScopes(token.Scopes),
			CreatedAt = token.CreatedAt,
			ExpiresAt = token.ExpiresAt,
			LastUsedAt = token.LastUsedAt,
			LastUsedIp = token.LastUsedIP,
			RevokedAt = token.RevokedAt,
			TokenLast4 = token.TokenLast4,
			AllowedIps = AllowedIPsOf(token),
			Token = secret
		};

		private static IReadOnlyList<string> AllowedIPsOf(ApiToken token) =>
			String.IsNullOrWhiteSpace(token.AllowedIPs) ? [] : token.AllowedIPs.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
	}
}
