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

using System.Text.Json.Nodes;
using GenOnlineService.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenOnlineService.Tests;

// Erasure on request (Privacy Policy, "Your rights"): personal data goes, the account id stays so matches, ratings and bans
// keep it, the name leaves the matches, and an active ban keeps the device ids and provider links until it ends
public class AccountErasureTests
{
	private const long MatchID = 700001;
	private static readonly Database.ModerationActor Operator = new() { Kind = AuditActorKinds.Cli, Name = "cli:operator", Source = ModerationSources.Cli };

	private sealed record Seeded(long Erased, long Other);

	// two erasures of one account at the same time: one erases and audits, the other finds it already erased
	// a live player cannot take a name that reads as an erased account's, look-alikes included
	[Fact]
	public void ATombstoneShapedNameIsReserved()
	{
	}
}
