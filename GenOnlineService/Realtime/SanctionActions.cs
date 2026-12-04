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

		// Adds the sanction only while none of its type is active, null when one is. The row lock on the player makes
		// every other such add for this player wait for the commit, on every copy, so two never both see none.
		private static async Task<Sanction?> AddUnlessActiveAsync(AppDbContext db, Int64 target, string type, string? reason, DateTime? expiresAt, Database.ModerationActor actor)
		{
			await using var transaction = await db.Database.BeginTransactionAsync();
			await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM users WHERE id = {target} FOR UPDATE");
			if (await Database.Moderation.ActiveSanctions(db, type, DateTime.UtcNow).AnyAsync(s => s.UserID == target))
			{
				return null;
			}
			Sanction sanction = await Database.Moderation.AddSanction(db, target, type, reason, expiresAt, actor);
			await transaction.CommitAsync();
			return sanction;
		}

		private static async Task<Failure> TargetOfflineAsync(IDbContextFactory<AppDbContext> dbFactory, Int64 target)
		{
			await using AppDbContext db = await dbFactory.CreateDbContextAsync();
			return await Database.Users.Exists(db, target) ? Result.Fail(ErrorCodes.ModerationTargetOffline) : Result.NotFound("user");
		}

		private static async Task<Result<CreateSanctionResponse>> MuteAsync(IDbContextFactory<AppDbContext> dbFactory, Database.ModerationActor actor, Int64 target, long? durationS, string? reason)
		{
			Failure? failure = CheckModeration(actor.UserID!.Value, target, reason) ?? CheckDuration(durationS, required: true);
			if (failure != null)
			{
				return failure.Value;
			}

			return await MuteAsActorAsync(dbFactory, actor, target, DateTime.UtcNow.AddSeconds(durationS!.Value), reason);
		}

		private static async Task<Result<CreateSanctionResponse>> MuteAsActorAsync(IDbContextFactory<AppDbContext> dbFactory, Database.ModerationActor actor, Int64 target, DateTime expiresAt, string? reason, bool unlessActive = false)
		{
			Sanction mute;
			await using (AppDbContext db = await dbFactory.CreateDbContextAsync())
			{
				if (!await Database.Users.Exists(db, target))
				{
					return Result.NotFound("user");
				}
				Sanction? added = unlessActive
					? await AddUnlessActiveAsync(db, target, SanctionTypes.Mute, reason, expiresAt, actor)
					: await Database.Moderation.AddSanction(db, target, SanctionTypes.Mute, reason, expiresAt, actor);
				if (added == null)
				{
					return AlreadyActive();
				}
				mute = added;

				// lobbies show the mute from the reloaded view
				await AccessControl.Reload(db);
			}

			ModerationNoticeEvent notice = new ModerationNoticeEvent { Action = ModerationAction.Mute, Reason = String.IsNullOrEmpty(reason) ? null : reason, ExpiresAt = expiresAt };
			await RealtimeOut.User(target).ModerationNotice(notice);
			await AnnounceMuteAsync(target, expiresAt);
			return Result.Success(new CreateSanctionResponse { SanctionId = mute.ID });
		}

		private static async Task<Result<CreateSanctionResponse>> BanAsync(IDbContextFactory<AppDbContext> dbFactory, Database.ModerationActor actor, Int64 target, long? durationS, string? reason)
		{
			Failure? failure = CheckModeration(actor.UserID!.Value, target, reason, reasonRequired: true) ?? CheckDuration(durationS, required: false);
			if (failure != null)
			{
				return failure.Value;
			}

			return await BanAsActorAsync(dbFactory, actor, target, durationS == null ? null : DateTime.UtcNow.AddSeconds(durationS.Value), reason);
		}

		private static async Task<Result<CreateSanctionResponse>> BanAsActorAsync(IDbContextFactory<AppDbContext> dbFactory, Database.ModerationActor actor, Int64 target, DateTime? expiresAt, string? reason, bool unlessActive = false)
		{
			Sanction ban;
			await using (AppDbContext db = await dbFactory.CreateDbContextAsync())
			{
				if (!await Database.Users.Exists(db, target))
				{
					return Result.NotFound("user");
				}
				Sanction? added = unlessActive
					? await AddUnlessActiveAsync(db, target, SanctionTypes.Ban, reason, expiresAt, actor)
					: await Database.Moderation.AddSanction(db, target, SanctionTypes.Ban, reason, expiresAt, actor);
				if (added == null)
				{
					return AlreadyActive();
				}
				ban = added;

				// the reload refuses new connections and revokes and closes the game sessions at once
				await AccessControl.Reload(db);
			}
			return Result.Success(new CreateSanctionResponse { SanctionId = ban.ID });
		}

		// Any staff permission reads the list, kicks are never active
		public static async Task<Result<SanctionsResponse>> ListAsync(IDbContextFactory<AppDbContext> dbFactory, Int64 target, bool activeOnly)
		{
			await using AppDbContext db = await dbFactory.CreateDbContextAsync();
			if (!await Database.Users.Exists(db, target))
			{
				return Result.NotFound("user");
			}

			List<Sanction> rows = await Database.Moderation.GetSanctions(db, target, activeOnly);
			Dictionary<long, (string Name, int Tag)> names = await RealtimeHub.NamesAsync(db, rows.Where(r => r.CreatedByID != null).Select(r => r.CreatedByID!.Value));

			SanctionInfo[] sanctions = rows.Select(row => new SanctionInfo
			{
				Id = row.ID,
				Type = TypeOf(row.Type),
				Reason = String.IsNullOrEmpty(row.Reason) ? null : row.Reason,
				CreatedAt = row.CreatedAt,
				ExpiresAt = row.Type == SanctionTypes.Kick ? null : row.ExpiresAt,
				LiftedAt = row.LiftedAt,
				CreatedBy = row.CreatedByID is long creator ? RealtimeMembers.Of(creator, names) : null
			}).ToArray();
			return Result.Success(new SanctionsResponse { Sanctions = sanctions });
		}

		// Lifts one mute or ban of this environment, lifting one that already ended succeeds and is still audited
		public static Task<Result<Empty>> LiftAsync(IDbContextFactory<AppDbContext> dbFactory, Int64 me, Int64 sanctionID, string? reason, Func<string, Task<Failure?>> requirePermission)
			=> LiftAsync(dbFactory, ApiActorOf(me), sanctionID, reason, requirePermission);

		public static async Task<Result<Empty>> LiftAsync(IDbContextFactory<AppDbContext> dbFactory, Database.ModerationActor actor, Int64 sanctionID, string? reason, Func<string, Task<Failure?>> requirePermission)
		{
			Int64 me = actor.UserID ?? throw new ArgumentException("Lifting a sanction needs the acting account", nameof(actor));
			await using AppDbContext db = await dbFactory.CreateDbContextAsync();
			Sanction? sanction = sanctionID > 0 ? await Database.Moderation.GetSanction(db, sanctionID) : null;
			if (sanction == null || sanction.Type == SanctionTypes.Kick)
			{
				return Result.NotFound("sanction");
			}

			string permission = sanction.Type == SanctionTypes.Mute ? Permissions.ModerationMute : Permissions.ModerationBan;
			Failure? failure = await requirePermission(permission) ?? CheckModeration(me, sanction.UserID, reason);
			if (failure != null)
			{
				return failure.Value;
			}

			// rows of a sign-in provider or another tool are managed there, like the bans revoke of the CLI
			if (sanction.Source != AuthoritySources.Local)
			{
				return Result.NotFound("sanction");
			}

			await LiftAndReloadAsync(db, sanction, reason, actor);
			return Result.Success();
		}

		// Removes a mute, ban or kick record of this environment with its appeal and evidence, ending an active mute or ban first as a lift does
		public static async Task<Result<Empty>> DeleteAsync(IDbContextFactory<AppDbContext> dbFactory, Database.ModerationActor actor, Int64 sanctionID, string? reason, GenOnlineService.Service.IMatchDataStore? store, Func<string, Task<Failure?>> requirePermission)
		{
			Int64 me = actor.UserID ?? throw new ArgumentException("Deleting a sanction needs the acting account", nameof(actor));
			if (await requirePermission(Permissions.SanctionsDelete) is Failure denied)
			{
				return denied;
			}

			await using AppDbContext db = await dbFactory.CreateDbContextAsync();
			Sanction? sanction = sanctionID > 0 ? await Database.Moderation.GetSanction(db, sanctionID) : null;
			if (sanction == null || sanction.Source != AuthoritySources.Local)
			{
				return Result.NotFound("sanction");
			}

			Failure? failure = CheckModeration(me, sanction.UserID, reason, reasonRequired: true);
			if (failure != null)
			{
				return failure.Value;
			}

			// a delete refused for a missing store must not end the sanction
			if (!await Database.Moderation.CanDeleteSanctionRecord(db, store, sanction.ID))
			{
				return Result.Fail(GenOnlineService.Rest.RestCodes.ServiceUnavailable, new { What = "match_data" });
			}

			if (sanction.Type != SanctionTypes.Kick && sanction.LiftedAt == null && (sanction.ExpiresAt == null || sanction.ExpiresAt > DateTime.UtcNow))
			{
				await LiftAndReloadAsync(db, sanction, reason, actor);
			}

			return await Database.Moderation.DeleteSanctionRecord(db, store, sanction.ID, reason!, actor)
				? Result.Success()
				: Result.Fail(GenOnlineService.Rest.RestCodes.ServiceUnavailable, new { What = "match_data" });
		}

		private static async Task LiftAndReloadAsync(AppDbContext db, Sanction sanction, string? reason, Database.ModerationActor actor)
		{
			await Database.Moderation.LiftSanction(db, sanction.ID, reason ?? String.Empty, actor);

			// a ban lets the player connect again without waiting for the reload tick, a mute leaves the lobby view current
			await AccessControl.Reload(db);
			if (sanction.Type == SanctionTypes.Mute)
			{
				// another mute of the player may still run
				Sanction? remaining = await Database.Moderation.GetActiveMute(db, sanction.UserID);
				if (remaining == null)
				{
					await RealtimeOut.User(sanction.UserID).ModerationNotice(new ModerationNoticeEvent { Action = ModerationAction.Unmute });
				}
				await AnnounceMuteAsync(sanction.UserID, remaining == null ? null : AccessControl.MutedUntilOf(remaining));
			}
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
			if (reason != null && reason.Length > ModerationManager.MaximumReasonLength)
			{
				return ReasonTooLong();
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

		public static Failure ReasonTooLong() => Result.Fail(ErrorCodes.ModerationReasonTooLong, new { Max = ModerationManager.MaximumReasonLength });

		private static SanctionType TypeOf(string restriction) => restriction switch
		{
			SanctionTypes.Kick => SanctionType.Kick,
			SanctionTypes.Mute => SanctionType.Mute,
			_ => SanctionType.Ban
		};
	}
}
