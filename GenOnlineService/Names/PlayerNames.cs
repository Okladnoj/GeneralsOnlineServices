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

using GenOnlineService.Identity;
using GenOnlineService.Realtime;
using Microsoft.EntityFrameworkCore;

namespace GenOnlineService.Names
{
	// Every rename (PATCH /api/v1/me, PATCH /api/v1/players/:id, the Discord bot): this environment owns names and tags
	public sealed class PlayerNames
	{
		private readonly IDbContextFactory<AppDbContext> m_dbFactory;

		public PlayerNames(IDbContextFactory<AppDbContext> dbFactory)
		{
			m_dbFactory = dbFactory;
		}

		public async Task<Result<Empty>> RenameSelfAsync(Int64 me, string? requested)
		{
			string name = requested ?? String.Empty;
			Failure? invalid = CheckRules(me, me, name);
			if (invalid != null)
			{
				return invalid.Value;
			}

			(Result<Empty> result, _) = await RenameAsync(me, name, $"user:{me}");
			return result;
		}

		public async Task<Result<Empty>> ChooseAsync(Int64 me, string? requested)
		{
			string name = (requested ?? String.Empty).Trim();
			Failure? invalid = CheckRules(me, me, name);
			if (invalid != null)
			{
				return invalid.Value;
			}
			// the placeholder's own shape would settle the debt and still look owed
			if (Database.DisplayNames.IsPlaceholderShaped(name))
			{
				return Result.Fail(ErrorCodes.NameReserved, new { Category = TextRules.TextCategories.Reserved });
			}

			bool found;
			NameChange? change;
			await AccessControl.NameChosen(me);
			return Result.Success();
		}

		// moderation.rename is checked by the caller
		public async Task<Result<Empty>> RenameByStaffAsync(Database.ModerationActor actor, Int64 target, string? requested, string? reason)
		{
			int actorRank = actor.UserID is Int64 actorID ? StaffRoles.Rank(actorID) : StaffRoles.AdminRank;
			Failure? failure = CheckStaff(actor.UserID, actorRank, target, StaffRoles.Rank(target), reason);
			if (failure != null)
			{
				return failure.Value;
			}

			string name = requested ?? String.Empty;
			Failure? invalid = CheckRules(target, actor.UserID, name);
			if (invalid != null)
			{
				return invalid.Value;
			}

			(string Name, int Tag)? before;

			(Result<Empty> result, bool renamed) = await RenameAsync(target, name, actor.Name);
			return result;
		}

		// moderation.rename is checked by the caller. Sets a neutral placeholder, the player owes a new name and every sign-in ends; audited with both names.
		// live is false outside the running service (the CLI), which can only revoke the stored sign-ins.
		public async Task<Result<Empty>> ResetNameByStaffAsync(Database.ModerationActor actor, Int64 target, string? reason, bool live = true)
		{
			int actorRank = actor.UserID is Int64 actorID ? StaffRoles.Rank(actorID) : StaffRoles.AdminRank;
			Failure? failure = CheckStaff(actor.UserID, actorRank, target, StaffRoles.Rank(target), reason);
			if (failure != null)
			{
				return failure.Value;
			}

			NameChange? change;
			return Result.Success();
		}

		public static ModerationNoticeEvent ResetNotice(string? reason) =>
			new ModerationNoticeEvent { Action = ModerationAction.NameReset, Reason = String.IsNullOrEmpty(reason) ? null : reason };

		public static Failure? CheckStaff(Int64? actorID, int actorRank, Int64 target, int targetRank, string? reason)
		{
			if (target <= 0 || target == actorID)
			{
				return Result.Invalid("id");
			}
			if (reason != null && reason.Length > ModerationManager.MaximumReasonLength)
			{
				return SanctionActions.ReasonTooLong();
			}
			if (actorRank <= targetRank)
			{
				return Result.Fail(ErrorCodes.ModerationTargetOutranks);
			}
			return null;
		}

		// reserved words apply unless the owner holds names.protected or the chooser (owner or renaming staff) holds names.unrestricted,
		// which still never allows the name of an erased account
		private static Failure? CheckRules(Int64 owner, Int64? actor, string name)
		{
			Failure? invalid = ProfileActions.CheckNameRules(name);
			if (invalid != null)
			{
				return invalid;
			}
			bool unrestricted = actor is Int64 actorID && StaffRoles.HasPermission(actorID, Permissions.NamesUnrestricted);
			if (unrestricted && !AccountErasure.IsTombstoneShaped(name))
			{
				return null;
			}
			return null;
		}

		private async Task<(Result<Empty> Result, bool Renamed)> RenameAsync(Int64 userID, string name, string changedBy)
		{
			LocalRenameOutcome outcome;
			NameChange? change;

			// any new name settles one the player owed
			await AccessControl.NameChosen(userID);
			return (Result.Success(), true);
		}
	}
}
