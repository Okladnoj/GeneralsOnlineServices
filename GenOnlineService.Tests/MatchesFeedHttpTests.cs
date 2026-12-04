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

using System.Buffers.Text;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GenOnlineService.Rest;
using Microsoft.AspNetCore.Authorization;
using Xunit;
using static GenOnlineService.Tests.MatchesLegacyHttpTests;

namespace GenOnlineService.Tests;

public class MatchesFeedHttpTests
{
	private sealed record Answer(int Status, JsonElement Body, string Link);

	// The query of one rel of a Link header
	private static string LinkQuery(string link, string rel)
	{
		string part = link.Split(", ").Single(p => p.EndsWith($"rel=\"{rel}\""));
		string url = part.Substring(1, part.IndexOf('>') - 1);
		return url.Substring(url.IndexOf('?'));
	}

	private static async Task<ProbeDatabase?> Seeded(string provider)
	{
		ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return null;
		await using AppDbContext db = probe.Open();
		db.Users.Add(new User { ID = 5, Username = "five", UsernameNormalized = "five", CreatedAt = MatchSeed.Origin, UpdatedAt = MatchSeed.Origin });
		for (long id = 1; id <= 5; ++id)
		{
			MatchSeed.Add(db, id, MatchSeed.Origin.AddMinutes(id), map: id == 2 ? "Alpine Assault" : "Tournament Desert", players: new SeedPlayer(5));
		}
		await db.SaveChangesAsync();
		return probe;
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task TheLinksAndCursorsWalkBothWays(string provider)
	{
		await using ProbeDatabase? probe = await Seeded(provider);
		if (probe == null) return;
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task AnUnknownPlayerIsNotFound(string provider)
	{
		await using ProbeDatabase? probe = await Seeded(provider);
		if (probe == null) return;
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task TheRetiredPagingParametersAreUnknownParameters(string provider)
	{
		await using ProbeDatabase? probe = await Seeded(provider);
		if (probe == null) return;
	}

	[Fact]
	public void TheListsNeedMatchHistoryRead()
	{
	}

	private static string CursorWith(string cursor, Action<JsonObject> change)
	{
		JsonObject json = JsonNode.Parse(Base64Url.DecodeFromChars(cursor))!.AsObject();
		change(json);
		return Base64Url.EncodeToString(Encoding.UTF8.GetBytes(json.ToJsonString()));
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task BadArgumentsAnswer400WithTheirCode(string provider)
	{
		await using ProbeDatabase? probe = await Seeded(provider);
		if (probe == null) return;
		string Q(string value) => Uri.EscapeDataString(value);
	}
}
