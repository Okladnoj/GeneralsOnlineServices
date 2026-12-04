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
using GenOnlineService.Rest;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Xunit;

namespace GenOnlineService.Tests;

public class AppealWindowTests
{
	private static readonly DateTime Now = new DateTime(2026, 11, 22, 12, 0, 0, DateTimeKind.Utc);

	private static Sanction Ban(DateTime? expires = null, DateTime? lifted = null, string type = SanctionTypes.Ban, string source = AuthoritySources.Local) =>
		new Sanction { ID = 1, UserID = 7, Type = type, Source = source, CreatedAt = Now.AddDays(-90), ExpiresAt = expires, LiftedAt = lifted };

	[Fact]
	public void AnActiveBanOrMuteMayBeAppealed()
	{
		Assert.True(Database.Appeals.CanAppeal(Ban(), Now));
		Assert.True(Database.Appeals.CanAppeal(Ban(expires: Now.AddDays(3)), Now));
		Assert.True(Database.Appeals.CanAppeal(Ban(type: SanctionTypes.Mute, expires: Now.AddDays(1)), Now));
	}

	[Fact]
	public void AnEndedSanctionMayBeAppealedForThirtyDays()
	{
		Assert.True(Database.Appeals.CanAppeal(Ban(expires: Now.AddDays(-30)), Now));
		Assert.False(Database.Appeals.CanAppeal(Ban(expires: Now.AddDays(-30).AddSeconds(-1)), Now));
		Assert.True(Database.Appeals.CanAppeal(Ban(lifted: Now.AddDays(-5)), Now));
		Assert.False(Database.Appeals.CanAppeal(Ban(lifted: Now.AddDays(-31)), Now));
	}

	[Fact]
	public void TheEarlierEndCountsWhenASanctionWasLiftedBeforeItExpired()
	{
		// lifted 40 days ago, would have expired 2 days ago: it ended 40 days ago
		Assert.False(Database.Appeals.CanAppeal(Ban(expires: Now.AddDays(-2), lifted: Now.AddDays(-40)), Now));
		// lifted in the future of its own expiry is not possible, a later lift of an expired one counts the expiry
		Assert.False(Database.Appeals.CanAppeal(Ban(expires: Now.AddDays(-40), lifted: Now.AddDays(-2)), Now));
	}

	[Fact]
	public void AKickAndASanctionOfAProviderCannotBeAppealed()
	{
		Assert.False(Database.Appeals.CanAppeal(Ban(type: SanctionTypes.Kick, expires: Now), Now));
		Assert.False(Database.Appeals.CanAppeal(Ban(source: AuthoritySources.Upstream("discord")), Now));
	}

	// A play-banned player's token is refused everywhere except on these two routes
	[Fact]
	public void OnlyTheSanctionAndAppealRoutesAllowABannedSession()
	{
		string[] allowed = typeof(Database.Appeals).Assembly.GetTypes()
			.SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
			.Where(m => m.GetCustomAttribute<AllowBannedSessionAttribute>() != null)
			.Select(m => m.DeclaringType!.Name + "." + m.Name)
			.Order().ToArray();

		Assert.Equal(new[] { "MeAppealsController.Create", "MeAppealsController.List" }, allowed);
	}
}
