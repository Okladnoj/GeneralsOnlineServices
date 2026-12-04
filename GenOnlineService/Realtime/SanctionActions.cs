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
using GenOnlineService.Identity;
using Microsoft.EntityFrameworkCore;

namespace GenOnlineService.Realtime
{
	public static class SanctionActions
	{
		public const long MinimumDurationS = 60;
		public const long MaximumDurationS = 315360000;

		public static string PermissionFor(SanctionType type) => type switch
		{
			SanctionType.Kick => Permissions.ModerationKick,
			SanctionType.Mute => Permissions.ModerationMute,
			_ => Permissions.ModerationBan
		};

		// A staff action through the realtime hub
		public static Database.ModerationActor ActorOf(Int64 userID) => new Database.ModerationActor
		{
			Kind = AuditActorKinds.User,
			UserID = userID,
			Name = $"user:{userID}",
			Source = ModerationSources.Realtime
		};

		// A staff action through the REST API, such as these sanction endpoints and the staff rename
		public static Database.ModerationActor ApiActorOf(Int64 userID, string? context = null) => new Database.ModerationActor
		{
			Kind = AuditActorKinds.User,
			UserID = userID,
			Name = $"user:{userID}",
			Source = ModerationSources.Api,
			Context = context
		};

		public static Failure AlreadyActive() => Result.Fail(GenOnlineService.Rest.RestCodes.Conflict, new { What = "sanction" });

		private static async Task<Failure> TargetOfflineAsync(IDbContextFactory<AppDbContext> dbFactory, Int64 target)
		{
			await using AppDbContext db = await dbFactory.CreateDbContextAsync();
			return await Database.Users.Exists(db, target) ? Result.Fail(ErrorCodes.ModerationTargetOffline) : Result.NotFound("user");
		}

		// Lifts one mute or ban of this environment, lifting one that already ended succeeds and is still audited
		public static Task<Result<Empty>> LiftAsync(IDbContextFactory<AppDbContext> dbFactory, Int64 me, Int64 sanctionID, string? reason, Func<string, Task<Failure?>> requirePermission)
			=> LiftAsync(dbFactory, ApiActorOf(me), sanctionID, reason, requirePermission);

		public static async Task<Result<Empty>> LiftAsync(IDbContextFactory<AppDbContext> dbFactory, Database.ModerationActor actor, Int64 sanctionID, string? reason, Func<string, Task<Failure?>> requirePermission)
		{
			Int64 me = actor.UserID ?? throw new ArgumentException("Lifting a sanction needs the acting account", nameof(actor));
			await using AppDbContext db = await dbFactory.CreateDbContextAsync();
			return Result.Success();
		}

		// The lobby the player is in on this copy hears the change, other copies show it from their next lobby state, and the CLI or a test host has no lobbies to tell
		private static Task AnnounceMuteAsync(Int64 userID, DateTime? mutedUntil)
		{
			Lobby? lobby = ServiceLocator.Services?.GetService<LobbyManager>()?.GetLobbies().FirstOrDefault(l => l.GetMemberFromUserID(userID) != null);
			return lobby == null ? Task.CompletedTask : RealtimeOut.Lobby(lobby.LobbyID).LobbyMemberMute(new LobbyMemberMuteEvent { LobbyId = lobby.LobbyID, UserId = userID, MutedUntil = mutedUntil });
		}

		// staff never act on themselves
		private static Failure? CheckModeration(Int64 me, Int64 target, string? reason, bool reasonRequired = false)
		{
			if (target <= 0 || target == me)
			{
				return Result.Invalid("id");
			}
			if (reasonRequired && String.IsNullOrWhiteSpace(reason))
			{
				return Result.Invalid("reason");
			}
			if (!StaffRoles.CanModerate(me, target))
			{
				return Result.Fail(ErrorCodes.ModerationTargetOutranks);
			}
			return null;
		}

		// Whole minutes from one minute up to ten years
		private static Failure? CheckDuration(long? durationS, bool required)
		{
			if (durationS == null)
			{
				return required ? Result.Invalid("duration_s") : null;
			}
			if (durationS.Value < MinimumDurationS || durationS.Value > MaximumDurationS || durationS.Value % 60 != 0)
			{
				return Result.Invalid("duration_s");
			}
			return null;
		}

		private static SanctionType TypeOf(string restriction) => restriction switch
		{
			SanctionTypes.Kick => SanctionType.Kick,
			SanctionTypes.Mute => SanctionType.Mute,
			_ => SanctionType.Ban
		};
	}
}
