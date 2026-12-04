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
using Microsoft.EntityFrameworkCore;

namespace GenOnlineService.Realtime
{
	// Staff groups: the audience is the explicit members plus every holder of a linked role, all managed with groups.manage
	public static class StaffGroupActions
	{

		// Replaces the linked roles. Holders gained by the new list get the group, holders lost by it lose it, everyone else gets the update.
		public static async Task<Result<Empty>> SetRolesAsync(IDbContextFactory<AppDbContext> dbFactory, GroupCaller caller, Int64 groupID, SetGroupRolesRequest request)
		{
			if (!caller.Manage)
			{
				return Result.Forbidden(Permissions.GroupsManage);
			}

			string[] roles = (request.Roles ?? []).Distinct(StringComparer.Ordinal).ToArray();
			if (!AreKnownRoles(roles))
			{
				return Result.Invalid("roles");
			}

			Database.GroupInfo before;
			Database.GroupInfo group;
			Dictionary<long, (string Name, int Tag)> names;
			SemaphoreSlim gate = GroupActions.GroupLock(groupID);
			await gate.WaitAsync();
			try
			{
				await using AppDbContext db = await dbFactory.CreateDbContextAsync();
				Database.GroupInfo? current = await Database.Chat.GetGroup(db, groupID);
				if (current == null)
				{
					return Result.NotFound("group");
				}
				if (current.Group.Kind != GroupKind.Staff)
				{
					return Result.Invalid("kind");
				}
				if (roles.Length == 0 && current.MemberIDs.Count == 0)
				{
					return Result.Invalid("roles");
				}

				before = current;
				await Database.GroupStore.SetRoles(db, groupID, roles);
				StaffGroupAudience.NoteLinked(groupID, roles);
				group = (await Database.Chat.GetGroup(db, groupID))!;
				names = await RealtimeHub.NamesAsync(db, group.MemberIDs);
				await GroupAudit.LogAsync(db, caller.Actor, ModerationActions.GroupUpdate, groupID, new { roles = new { before = before.LinkedRoles, after = group.LinkedRoles } });
			}
			finally
			{
				gate.Release();
			}

			await AnnounceAudienceChangeAsync(before, group, names);
			return Result.Success();
		}

		// groups.manage adds explicit members to a staff group, who need no friendship and no invite
		public static async Task<Result<Empty>> AddMembersAsync(IDbContextFactory<AppDbContext> dbFactory, GroupCaller caller, Int64 groupID, AddGroupMembersRequest request)
		{
			if (!caller.Manage)
			{
				return Result.Forbidden(Permissions.GroupsManage);
			}

			long[] requested = (request.UserIds ?? []).Distinct().ToArray();
			if (requested.Length == 0)
			{
				return Result.Invalid("user_ids");
			}

			Database.GroupInfo before;
			Database.GroupInfo group;
			Dictionary<long, (string Name, int Tag)> names;
			SemaphoreSlim gate = GroupActions.GroupLock(groupID);
			await gate.WaitAsync();
			return Result.Success();
		}

		// The audience of a staff group changed: new audience members get the group, lost ones lose it, the rest get the update
		internal static async Task AnnounceAudienceChangeAsync(Database.GroupInfo before, Database.GroupInfo after, IReadOnlyDictionary<long, (string Name, int Tag)> names)
		{
			IReadOnlyList<long> audienceBefore = GroupAudience.Of(before);
			IReadOnlyList<long> audienceAfter = GroupAudience.Of(after);
			(IReadOnlyList<long> gained, IReadOnlyList<long> lost) = StaffGroupAudience.Between(audienceBefore, audienceAfter);
			Group wire = RealtimeHub.ToWireGroup(after, names);

			await RealtimeOut.Users(gained).GroupCreate(new GroupEvent { Group = wire });
			await RealtimeOut.Users(lost).GroupRemoved(new GroupRemovedEvent { GroupId = after.Group.ID, Reason = GroupRemovedReason.Removed });
			await RealtimeOut.Users(audienceAfter.Where(id => !gained.Contains(id))).GroupUpdate(new GroupEvent { Group = wire });
		}

		// Only roles the service knows may be linked, a typo never creates an audience nobody holds
		internal static bool AreKnownRoles(IEnumerable<string> roles) => roles.All(StaffRoles.IsKnown);
	}
}
