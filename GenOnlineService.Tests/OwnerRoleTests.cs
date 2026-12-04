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
using GenOnlineService.Rest;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Xunit;

namespace GenOnlineService.Tests;

public class OwnerRoleRulesTests
{
	private static IReadOnlySet<string> Set(params string[] items) => new HashSet<string>(items, StringComparer.Ordinal);

	private static RoleDefinition Owner => RoleCatalog.Defaults.Roles[RoleCatalog.Owner];

	private static RoleChange Wanted(string displayName, IReadOnlySet<string> permissions) => new(RoleCatalog.Owner, displayName, "#112233", "Edited", Owner.Position, permissions, "BOSS");

	[Fact]
	public void AnOwnerRenamesAndRecoloursTheOwnerRoleAndDropsAPermissionThatIsNotProtected()
	{
		HashSet<string> kept = new(Permissions.Human, StringComparer.Ordinal);
		kept.Remove(Permissions.ServerStats);

		Assert.Null(RoleDefinitionRules.CheckUpdate(RoleCatalog.Defaults, RoleCatalog.OwnerPosition, Permissions.Human, Owner, Wanted("Founder", kept)));
	}

	[Fact]
	public void ASaveThatDropsAProtectedPermissionIsRefused()
	{
		HashSet<string> dropped = new(Permissions.Human, StringComparer.Ordinal);
		dropped.Remove(Permissions.RolesManage);

		Failure? failure = RoleDefinitionRules.CheckUpdate(RoleCatalog.Defaults, RoleCatalog.OwnerPosition, Permissions.Human, Owner, Wanted("Owner", dropped));

		Assert.Equal(RestCodes.RolePermissionProtected, failure?.Code);
		Assert.Contains(Permissions.RolesManage, JsonSerializer.Serialize(failure!.Value.Params));
	}

	[Fact]
	public void OnlyAnOwnerEditsTheOwnerRole()
	{
		Failure? failure = RoleDefinitionRules.CheckUpdate(RoleCatalog.Defaults, RoleCatalog.AdminPosition, Permissions.Human, Owner, Wanted("Owner", Permissions.Human));

		Assert.Equal(RestCodes.RoleRank, failure?.Code);
		Assert.False(RoleDefinitionRules.CanManage(RoleCatalog.AdminPosition, Owner));
		Assert.True(RoleDefinitionRules.CanManage(RoleCatalog.OwnerPosition, Owner));
	}

	[Fact]
	public void TheKeyAndTheRankOfTheOwnerRoleStayFixedAndItIsNeverDeleted()
	{
		RoleChange moved = Wanted("Owner", Permissions.Human) with { Position = Owner.Position - 1 };
		RoleChange renamed = Wanted("Owner", Permissions.Human) with { Name = "boss" };

		Assert.Equal("invalid_argument", RoleDefinitionRules.CheckUpdate(RoleCatalog.Defaults, RoleCatalog.OwnerPosition, Permissions.Human, Owner, moved)?.Code);
		Assert.Equal("invalid_argument", RoleDefinitionRules.CheckUpdate(RoleCatalog.Defaults, RoleCatalog.OwnerPosition, Permissions.Human, Owner, renamed)?.Code);
		Assert.Equal(RestCodes.RoleLocked, RoleDefinitionRules.CheckDelete(RoleCatalog.OwnerPosition, Owner)?.Code);
	}

	[Fact]
	public void AnOwnerRoleStoredWithoutTheProtectedPermissionStillHoldsIt()
	{
		RoleCatalog catalog = RoleCatalog.From([Owner with { Permissions = Set(Permissions.ServerStats) }]);

		Assert.Equal([Permissions.RolesManage, Permissions.ServerStats], catalog.Roles[RoleCatalog.Owner].Permissions.Order(StringComparer.Ordinal));
	}
}
