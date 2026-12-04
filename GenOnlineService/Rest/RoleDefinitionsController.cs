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
using GenOnlineService.OpenApi;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace GenOnlineService.Rest
{
	// Giving a role to a player stays with the player routes (RolesController). Every change is audited and applies at once
	[ApiController]
	[Authorize(Policy = PermissionPolicies.Prefix + Permissions.RolesManage)]
	public sealed class RoleDefinitionsController : ControllerBase
	{
		private readonly IDbContextFactory<AppDbContext> m_dbFactory;

		public RoleDefinitionsController(IDbContextFactory<AppDbContext> dbFactory)
		{
			m_dbFactory = dbFactory;
		}

		// Read from the database rows so a change made a moment ago counts. A service account token acts with admin standing and the permissions its token carries
		private async Task<(int Position, IReadOnlySet<string> Permissions)> CallerAsync(AppDbContext db, Database.ModerationActor actor)
		{

			var held = new HashSet<string>(User.FindAll(TokenPrincipal.PermissionClaim).Select(c => c.Value).Where(Permissions.IsRoleAssignable), StringComparer.Ordinal);
			return (StaffRoles.AdminRank, held);
		}

		private static RoleResponse Describe(RoleDefinition role, int callerPosition, IReadOnlyDictionary<string, int> members) => new()
		{
			Name = role.Name,
			DisplayName = role.DisplayName,
			Color = role.Color,
			Tag = role.Tag,
			Description = role.Description,
			Position = role.Position,
			BuiltIn = role.BuiltIn,
			Locked = role.Name == RoleCatalog.Owner,
			ProtectedPermissions = role.Name == RoleCatalog.Owner ? RoleCatalog.OwnerProtected.Order(StringComparer.Ordinal).ToList() : [],
			Manageable = RoleDefinitionRules.CanManage(callerPosition, role),
			Permissions = role.Permissions.Order(StringComparer.Ordinal).ToList(),
			MemberCount = role.Name == RoleCatalog.Everyone ? 0 : members.GetValueOrDefault(role.Name)
		};

		private async Task<(RoleWriteRequest? Body, Failure? Failure)> ReadBodyAsync()
		{
			if (Request.ContentLength == 0)
			{
				return (null, null);
			}

			// only JSON, as [FromBody] enforced: a cross-site form cannot send application/json without a preflight
			if (!Request.HasJsonContentType())
			{
				return (null, Result.Invalid("body"));
			}

			try
			{
				using StreamReader reader = new StreamReader(Request.Body);
				string text = await reader.ReadToEndAsync();
				return String.IsNullOrWhiteSpace(text) ? (null, null) : (JsonSerializer.Deserialize<RoleWriteRequest>(text, ApiResults.Json), null);
			}
			catch (JsonException ex)
			{
				string field = ex.Path is string path && path.StartsWith("$.", StringComparison.Ordinal) ? path.Substring(2) : "body";
				return (null, Result.Invalid(field));
			}
		}

		private static string? Clean(string? text) => String.IsNullOrWhiteSpace(text) ? null : text.Trim();

		private static HashSet<string>? CleanPermissions(IReadOnlyList<string?>? permissions)
		{
			var result = new HashSet<string>(StringComparer.Ordinal);
			foreach (string? permission in permissions ?? [])
			{
				if (String.IsNullOrWhiteSpace(permission))
				{
					return null;
				}
				result.Add(permission.Trim().ToLowerInvariant());
			}
			return result;
		}

		[EndpointSummary("Lists every permission a role can hold, with its area and meaning and whether the caller holds it.")]
		[ProducesResponseType<PermissionsResponse>(StatusCodes.Status200OK)]
		[HttpGet("~/api/v1/permissions")]
		[AllowSignInCookie]
		public async Task<IActionResult> Catalog()
		{
			await using AppDbContext db = await m_dbFactory.CreateDbContextAsync();
			(_, IReadOnlySet<string> held) = await CallerAsync(db, CallerActors.Of(User));
			return RestResults.Ok(new PermissionsResponse { Permissions = PermissionCatalog.For(held) });
		}

		[EndpointSummary("Creates a role below the caller's own highest role.")]
		[ProducesResponseType<RoleResponse>(StatusCodes.Status201Created)]
		[HttpPost("~/api/v1/roles")]
		[AllowSignInCookie]
		[ApiRequestBody(typeof(RoleWriteRequest))]
		public async Task<IActionResult> Create()
		{
			(RoleWriteRequest? body, Failure? malformed) = await ReadBodyAsync();
			if (malformed != null)
			{
				return RestResults.Fail(malformed.Value);
			}

			string name = Clean(body?.Name)?.ToLowerInvariant() ?? String.Empty;
			HashSet<string>? permissions = CleanPermissions(body?.Permissions);
			if (body == null || permissions == null)
			{
				return RestResults.Invalid(body == null ? "name" : "permissions");
			}

			await using AppDbContext db = await m_dbFactory.CreateDbContextAsync();
			RoleCatalog catalog = await Database.StoredRoles.LoadCatalogAsync(db);
			Database.ModerationActor actor = CallerActors.Of(User);
			(int callerPosition, IReadOnlySet<string> held) = await CallerAsync(db, actor);

			int? position = body.Position ?? (body.Above != null ? RoleDefinitionRules.PositionAbove(catalog, body.Above, callerPosition) : null);
			if (position == null)
			{
				return body.Above != null ? RestResults.Fail(RestCodes.RolePositionTaken, new { Above = body.Above }) : RestResults.Invalid("position");
			}

			var wanted = new RoleChange(name, Clean(body.DisplayName) ?? name, Clean(body.Color), Clean(body.Description), position.Value, permissions, Clean(body.Tag));
			Failure? failure = RoleDefinitionRules.CheckCreate(catalog, callerPosition, held, wanted);
			if (failure != null)
			{
				return RestResults.Fail(failure.Value);
			}

			if (!await Database.StoredRoles.CreateAsync(db, wanted, actor, DateTime.UtcNow))
			{
				return RestResults.Fail(RestCodes.Conflict);
			}

			await StaffRoles.Reload(db);
			RoleCatalog after = await Database.StoredRoles.LoadCatalogAsync(db);
			return RestResults.Created(Describe(after.Roles[name], callerPosition, new Dictionary<string, int>()));
		}

		[EndpointSummary("Deletes a custom role and takes it from everyone who held it.")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[HttpDelete("~/api/v1/roles/{name}")]
		[AllowSignInCookie]
		public async Task<IActionResult> Delete(string name)
		{
			await using AppDbContext db = await m_dbFactory.CreateDbContextAsync();
			RoleCatalog catalog = await Database.StoredRoles.LoadCatalogAsync(db);
			if (!catalog.Roles.TryGetValue(name.ToLowerInvariant(), out RoleDefinition? existing))
			{
				return RestResults.NotFound("role");
			}

			Database.ModerationActor actor = CallerActors.Of(User);
			(int callerPosition, _) = await CallerAsync(db, actor);
			Failure? failure = RoleDefinitionRules.CheckDelete(callerPosition, existing);
			if (failure != null)
			{
				return RestResults.Fail(failure.Value);
			}
			await StaffRoles.Reload(db);
			return NoContent();
		}
	}
}
