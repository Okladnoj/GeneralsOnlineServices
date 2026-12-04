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
using GenOnlineService.OpenApi;
using GenOnlineService.Realtime;
using GenOnlineService.Rest;
using GenOnlineService.Service;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
using System.Text.Json;
using Xunit;

namespace GenOnlineService.Tests;

public class DeletePermissionTests
{
	[Fact]
	public void OwnerAndAdminHoldBothDeletePermissionsAndModeratorNeither()
	{
		RoleCatalog catalog = RoleCatalog.Defaults;

		foreach (string role in new[] { RoleCatalog.Owner, RoleCatalog.Admin })
		{
			Assert.Contains(Permissions.SanctionsDelete, catalog.Roles[role].Permissions);
			Assert.Contains(Permissions.RulesDelete, catalog.Roles[role].Permissions);
		}
		Assert.DoesNotContain(Permissions.SanctionsDelete, catalog.Roles[RoleCatalog.Moderator].Permissions);
		Assert.DoesNotContain(Permissions.RulesDelete, catalog.Roles[RoleCatalog.Moderator].Permissions);
		Assert.DoesNotContain(Permissions.SanctionsDelete, catalog.EveryoneRole.Permissions);
		Assert.DoesNotContain(Permissions.RulesDelete, catalog.EveryoneRole.Permissions);
	}

	[Fact]
	public void TheRoleEditorListsBothWithALabelAndADescription()
	{
		foreach (string name in new[] { "sanctions.delete", "rules.delete" })
		{
			var entry = PermissionCatalog.Entries.Single(e => e.Name == name);
			Assert.Equal("Moderation", entry.Area);
			Assert.False(String.IsNullOrWhiteSpace(entry.Label));
			Assert.False(String.IsNullOrWhiteSpace(entry.Description));
			Assert.Contains(name, Permissions.Human);
		}
	}

	[Fact]
	public void TheDeleteRouteNeedsItsPermissionAndTheLiftRouteIsUnchanged()
	{
		MethodInfo sanction = typeof(Api.ModerationController).GetMethod(nameof(Api.ModerationController.DeleteSanction))!;
		Assert.Equal([Permissions.SanctionsDelete], sanction.GetCustomAttribute<ApiPermissionAttribute>()!.AnyOf);
		Assert.Equal("~/api/v1/sanctions/{sanctionID:long}/record", sanction.GetCustomAttribute<Microsoft.AspNetCore.Mvc.HttpDeleteAttribute>()!.Template);

		MethodInfo lift = typeof(Api.ModerationController).GetMethod(nameof(Api.ModerationController.LiftSanction))!;
		Assert.Equal("~/api/v1/sanctions/{sanctionID:long}", lift.GetCustomAttribute<Microsoft.AspNetCore.Mvc.HttpDeleteAttribute>()!.Template);
	}
}
