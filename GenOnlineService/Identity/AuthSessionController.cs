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

using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GenOnlineService.Identity
{
	public sealed class AuthSessionRequest
	{
		[JsonPropertyName("machine_guid")] public string? MachineGuid { get; set; }
		[JsonPropertyName("mac_addr")] public string? MacAddress { get; set; }
		[JsonPropertyName("vol_serial")] public string? VolumeSerial { get; set; }

		[JsonPropertyName("exe_crc")] public uint? ExeCrc { get; set; }
		[JsonPropertyName("ini_crc")] public uint? IniCrc { get; set; }
		[JsonPropertyName("anticheat_id")] public int? AnticheatID { get; set; }

		[JsonPropertyName("data_archives")] public List<string>? DataArchives { get; set; }
		[JsonPropertyName("content_hashes")] public Dictionary<string, uint>? ContentHashes { get; set; }
	}

	[ApiController]
	public sealed class AuthSessionController : ControllerBase
	{
		private const int MaximumDeviceValueLength = 256;

		private readonly IDbContextFactory<AppDbContext> m_dbFactory;
		private readonly IOpenIddictAuthorizationManager m_authorizations;
		private readonly IOpenIddictTokenManager m_tokens;

		public AuthSessionController(IDbContextFactory<AppDbContext> dbFactory, IOpenIddictAuthorizationManager authorizations, IOpenIddictTokenManager tokens)
		{
			m_dbFactory = dbFactory;
			m_authorizations = authorizations;
			m_tokens = tokens;
		}

		private static object Problem(string error, object? parameters = null) => new { error, @params = parameters ?? new { } };

		[EndpointSummary("Lists the data tables a game client hashes for its session registration.")]
		[ProducesResponseType<GenOnlineService.OpenApi.AuthContentTablesResponse>(StatusCodes.Status200OK)]
		[HttpGet("~/api/v1/auth/session/content")]
		[Authorize(Roles = "GameClient")]
		public IActionResult ContentTables()
		{
			RegisteredClient? client = ClientRegistry.FindEnabled(TokenHelper.GetClientID(this));
			return Ok(new { tables = client == null ? Array.Empty<string>() : AntiCheatDataRules.Tables(client.Game) });
		}

		[EndpointSummary("Ends the game session of this sign-in and revokes its refresh tokens.")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[HttpDelete("~/api/v1/auth/session")]
		[Authorize(Roles = "GameClient,ChatClient,GameLauncher")]
		public async Task<IActionResult> Unregister()
		{
			Int64 userID = TokenHelper.GetUserID(this);
			EUserSessionType sessionType = TokenHelper.GetSessionType(this);
			string? authorizationID = User.FindFirst(SessionTokenHandler.AuthorizationIDClaim)?.Value;

			// only this sign-in ends, another install of the same session type keeps its session
			if (String.IsNullOrEmpty(authorizationID))
			{
				await GameSessions.RemoveAsync(userID, sessionType);
				await SessionRevocation.CloseRealtime(userID, sessionType);
				await WebSocketManager.ClearDataFromUser(userID, sessionType);
				return NoContent();
			}

			// the registration goes first and the revocation before the close, so a connection still opening is refused when it checks again
			await GameSessions.RemoveSignInAsync(authorizationID);
			try
			{
				object? authorization = await m_authorizations.FindByIdAsync(authorizationID);
				if (authorization != null && await m_authorizations.GetSubjectAsync(authorization) == userID.ToString(CultureInfo.InvariantCulture))
				{
					await m_authorizations.TryRevokeAsync(authorization);
					await m_tokens.RevokeByAuthorizationIdAsync(authorizationID);
				}
			}
			finally
			{
				await SignInRevocation.EndAsync(authorizationID);
			}

			return NoContent();
		}

		// privileged, so only through a CLI-minted token
		[EndpointSummary("Signs a user out everywhere.")]
		[ProducesResponseType<GenOnlineService.OpenApi.RevokeSessionsResponse>(StatusCodes.Status200OK)]
		[HttpPost("~/api/v1/users/{id:long}/revoke_sessions")]
		[Authorize(Policy = PermissionPolicies.Prefix + Permissions.UsersRevoke)]
		public async Task<IActionResult> RevokeSessions(Int64 id)
		{
			await using AppDbContext db = await m_dbFactory.CreateDbContextAsync();
			if (!await db.Users.AnyAsync(u => u.ID == id))
			{
				return NotFound(Problem("not_found", new { what = "user" }));
			}

			int revoked = await SessionRevocation.RevokeUser(id, false, "revoke_sessions");

			db.AuditLog.Add(new AuditLogEntry
			{
				CreatedAt = DateTime.UtcNow,
				ActorKind = AuditActorKinds.ServiceAccount,
				ActorID = ApiTokenPrincipals.TokenID(User),
				Actor = User.Identity?.Name ?? "token",
				Action = "revoke_sessions",
				TargetKind = AuditTargetKinds.User,
				TargetID = id,
				Source = "api",
				Details = JsonSerializer.Serialize(new { authorizations = revoked })
			});
			await db.SaveChangesAsync();

			return Ok(new { revoked_authorizations = revoked });
		}
	}
}
