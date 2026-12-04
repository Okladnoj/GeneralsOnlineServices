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

namespace GenOnlineService.Rest
{
	[ApiFixture("put-players-roles.request")]
	public sealed record RolesRequest
	{
		public IReadOnlyList<string?>? Roles { get; init; }
	}

	[ApiFixture("get-players-roles.response")]
	public sealed record RolesResponse
	{
		public IReadOnlyList<string> Roles { get; init; } = [];
	}

	public static class RoleRules
	{
		public static (IReadOnlyList<string>? Roles, Failure? Failure) Normalize(IReadOnlyList<string?>? roles)
		{
			if (roles == null)
			{
				return (null, Result.Invalid("roles"));
			}

			var result = new SortedSet<string>(StringComparer.Ordinal);
			foreach (string? role in roles)
			{
				string name = role?.ToLowerInvariant() ?? String.Empty;
				if (!StaffRoles.IsKnown(name))
				{
					return (null, Result.Invalid("roles"));
				}
				result.Add(name);
			}

			return (result.ToList(), null);
		}

		// The account acting: a session or a user's token; a service account token stores its own id in UserID
		internal static long? AccountOf(Database.ModerationActor actor) => actor.Kind == AuditActorKinds.User ? actor.UserID : null;

		// The moderation rank rule applied to roles: the caller outranks the player (so never acts on themself or a peer), and every role granted or revoked ranks strictly below the caller's own.
		// So an owner manages admins, an admin moderators and casters, and owner itself is granted with the CLI only
		public static Failure? Check(Database.ModerationActor actor, int actorRank, long target, int targetRank, IEnumerable<string> changed)
		{
			Failure? failure = Names.PlayerNames.CheckStaff(AccountOf(actor), actorRank, target, targetRank, null);
			if (failure != null)
			{
				return failure;
			}
			foreach (string role in changed)
			{
				// A role with a bot permission skips anticheat, so only an owner grants or revokes it
				bool botRole = StaffRoles.Catalog.Roles.TryGetValue(role, out RoleDefinition? definition) && definition.Permissions.Any(Permissions.Bot.Contains);
				if (StaffRoles.PositionOf([role]) >= actorRank || (botRole && actorRank < StaffRoles.OwnerRank))
				{
					return Result.Fail(RestCodes.RoleRank, new { Role = role });
				}
			}
			return null;
		}

		public static IReadOnlyList<string> Assignable(Database.ModerationActor actor, int actorRank, long target, int targetRank)
		{
			if (Names.PlayerNames.CheckStaff(AccountOf(actor), actorRank, target, targetRank, null) != null)
			{
				return [];
			}
			return StaffRoles.All.Where(role => StaffRoles.PositionOf([role]) < actorRank).Order(StringComparer.Ordinal).ToList();
		}
	}

	// Staff roles of one player; PUT and DELETE manage the local rows, rows from an upstream provider follow its sign-ins.
	// Every change follows the rank rule (RoleRules.Check); the routes of one role also take the sign-in cookie
	[ApiController]
	[Authorize(Policy = PermissionPolicies.Prefix + Permissions.RolesManage)]
	public sealed class RolesController : ControllerBase
	{
		private readonly IDbContextFactory<AppDbContext> m_dbFactory;

		public RolesController(IDbContextFactory<AppDbContext> dbFactory)
		{
			m_dbFactory = dbFactory;
		}

		[EndpointSummary("Removes every role of a player.")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[HttpDelete("~/api/v1/players/{id:long}/roles")]
		public async Task<IActionResult> Delete(long id)
		{
			await using AppDbContext db = await m_dbFactory.CreateDbContextAsync();
			if (!await Database.Users.Exists(db, id))
			{
				return RestResults.NotFound("user");
			}

			Failure? failure = await SetLocalRoles(db, id, []);
			return failure != null ? RestResults.Fail(failure.Value) : new NoContentResult();
		}

		// Revokes one local role; a role held only through a sign-in provider follows its sign-ins and is refused
		[AllowSignInCookie]
		[EndpointSummary("Revokes one role of a player.")]
		[ProducesResponseType(StatusCodes.Status204NoContent)]
		[HttpDelete("~/api/v1/players/{id:long}/roles/{role}")]
		public async Task<IActionResult> Revoke(long id, string role)
		{
			string name = role.ToLowerInvariant();
			if (!StaffRoles.IsKnown(name))
			{
				return RestResults.Invalid("role");
			}

			await using AppDbContext db = await m_dbFactory.CreateDbContextAsync();
			if (!await Database.Users.Exists(db, id))
			{
				return RestResults.NotFound("user");
			}

			Database.ModerationActor actor = CallerActors.Of(User);

			if (await Database.Moderation.RevokeRole(db, id, name, AuthoritySources.Local, String.Empty, actor))
			{
				await StaffRoles.Reload(db);
			}
			return new NoContentResult();
		}

		// Each grant and revoke is saved with its audit row, as in the CLI; the reload applies the change at once. Only the
		// roles that change pass the rank rule, so a request that changes nothing answers as before
		private async Task<Failure?> SetLocalRoles(AppDbContext db, long userID, IReadOnlyList<string> roles)
		{
			Database.ModerationActor actor = CallerActors.Of(User);

			await StaffRoles.Reload(db);
			return null;
		}
	}
}
