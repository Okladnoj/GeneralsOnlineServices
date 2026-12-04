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

using GenOnlineService.Realtime;

namespace GenOnlineService.Names
{
	// Every rename (PATCH /api/v1/me, PATCH /api/v1/players/:id, the Discord bot): this environment owns names and tags
	public sealed class PlayerNames
	{

		public async Task<Result<Empty>> ChooseAsync(Int64 me, string? requested)
		{
			string name = (requested ?? String.Empty).Trim();

			bool found;
			return Result.Success();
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
			if (actorRank <= targetRank)
			{
				return Result.Fail(ErrorCodes.ModerationTargetOutranks);
			}
			return null;
		}
	}
}
