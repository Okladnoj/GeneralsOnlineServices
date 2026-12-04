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
using System.Globalization;

namespace GenOnlineService.Rest
{
	public readonly record struct PlayerListArgs(bool Online, string? Search, int? Tag = null);

	public static class PlayerArgs
	{
		public const int MinSearchLength = 2;
		public const int MaxIds = 100;

		// At least one filter: online=true or a search of 2 or more characters; there is no unfiltered list of every account
		public static (PlayerListArgs Args, Failure? Failure) ReadList(IQueryCollection query)
		{
			bool online = false;
			if (query.TryGetValue("online", out var onlineText) && !bool.TryParse(onlineText, out online))
			{
				return (default, Result.Invalid("online"));
			}

			string? search = query.TryGetValue("search", out var searchText) ? searchText.ToString().Trim() : null;
			if (search != null && search.Length < MinSearchLength)
			{
				return (default, Result.Invalid("search"));
			}
			if (!online && search == null)
			{
				return (default, Result.Invalid("search"));
			}

			int? tag = null;
			int hash = search == null ? -1 : search.LastIndexOf('#');
			if (hash >= 0)
			{
				string tagText = search![(hash + 1)..].Trim();
				search = search[..hash].Trim();
				if (search.Length == 0 || tagText.Length > 4 || !tagText.All(char.IsAsciiDigit) || !int.TryParse(tagText, NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value < Database.DisplayNames.MinTag)
				{
					return (default, Result.Invalid("search"));
				}
				tag = value;
			}
			return (new PlayerListArgs(online, search, tag), null);
		}

		// A comma separated list of 1 to 100 positive ids; duplicates are dropped, the first position is kept
		public static (IReadOnlyList<long> Ids, Failure? Failure) ReadIds(string? text)
		{
			if (String.IsNullOrEmpty(text))
			{
				return ([], Result.Invalid("ids"));
			}

			List<long> ids = new();
			HashSet<long> seen = new();
			foreach (string part in text.Split(','))
			{
				if (!long.TryParse(part.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long id) || id < 1)
				{
					return ([], Result.Invalid("ids"));
				}
				if (seen.Add(id))
				{
					ids.Add(id);
				}
			}
			return ids.Count > MaxIds ? ([], Result.Invalid("ids")) : (ids, null);
		}
	}

	public static class PlayerSearch
	{
		// The one player holding Name#tag: the name as the prefix search normalises it, the tag as a number
		public static async Task<(int Total, List<Database.PublicPlayer> Page)> ByNameAndTag(AppDbContext db, string name, int tag, int skip, int take)
		{
			string normalized = NameNormalizer.Normalize(name);
			IQueryable<User> matches = Database.PublicPlayers.Visible(db).Where(u => u.UsernameNormalized == normalized && u.NameTag == tag);
			int total = await matches.CountAsync();
			List<Database.PublicPlayer> page = await matches
				.OrderBy(u => u.ID)
				.Skip(skip)
				.Take(take)
				.Select(u => new Database.PublicPlayer(u.ID, u.Username, u.NameTag, u.CreatedAt))
				.ToListAsync();
			return (total, page);
		}
	}
}
