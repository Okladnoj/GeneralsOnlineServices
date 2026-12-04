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

using System.Collections.Concurrent;

namespace GenOnlineService.Catalog
{
	public static class CatalogResources
	{
		public const string Playlists = "playlists";
		public const string Rules = "rules";
		public const string Motd = "motd";
		public const string Channels = "channels";
	}

	// The reconcile tick catches Redis messages a copy missed.
	public static class CatalogSignals
	{
		private static readonly ConcurrentDictionary<string, Func<AppDbContext, Task>> s_reloaders = new(StringComparer.Ordinal);

		public static void Register(string resource, Func<AppDbContext, Task> reload) => s_reloaders[resource] = reload;

		public static async Task ChangedAsync(AppDbContext db, string resource, long version)
		{
		}
	}
}
