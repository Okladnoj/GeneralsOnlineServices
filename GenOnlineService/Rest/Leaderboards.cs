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
using GenOnlineService.OpenApi;
using GenOnlineService.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

namespace GenOnlineService.Rest
{
	public static class LeaderboardIds
	{
		public const string Elo = "elo";

		public static bool IsKnown(string id) => id == Elo;
	}

	public static class LeaderboardArgs
	{
		public static (string? Game, Failure? Failure) ReadGame(IQueryCollection query)
		{
			if (!query.TryGetValue("game", out var text))
			{
				return (ClientGames.ZeroHour, null);
			}
			return text.Count == 1 && ClientGames.Rated.Contains(text[0]) ? (text[0], null) : (null, Result.Invalid("game"));
		}

		// The game named in the query, else the game of the calling client, else Zero Hour
		public static (string? Game, Failure? Failure) ReadCallerGame(ControllerBase controller)
		{
			if (controller.Request.Query.ContainsKey("game"))
			{
				return ReadGame(controller.Request.Query);
			}
			return (ClientGames.RatedOf(GenOnlineService.Identity.ClientRegistry.Find(TokenHelper.GetClientID(controller))?.Game ?? ClientGames.ZeroHour), null);
		}
	}

	public sealed record LeaderboardEntryView
	{
		public int Rank { get; init; }
		public long UserId { get; init; }
		public string Name { get; init; } = "";
		// "0042": Name#tag is unique, the name alone is not
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string? Tag { get; init; }
		public int Rating { get; init; }
		public int Matches { get; init; }
	}

	[ApiFixture("get-leaderboards.response")]
	public sealed record LeaderboardResponse
	{
		public string Id { get; init; } = "";
		public string Game { get; init; } = "";
		public IReadOnlyList<LeaderboardEntryView> Entries { get; init; } = [];
	}

	// Public, so the website shows rankings without a session
	[ApiController]
	[AllowAnonymous]
	public sealed class LeaderboardsController : ControllerBase
	{
		private readonly IDbContextFactory<AppDbContext> m_dbFactory;

		public LeaderboardsController(IDbContextFactory<AppDbContext> dbFactory)
		{
			m_dbFactory = dbFactory;
		}
	}
}
