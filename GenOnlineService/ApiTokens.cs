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


namespace GenOnlineService
{

	public static class ApiTokenCache
	{

		public sealed class Entry
		{
			public Int64 ID { get; init; }
			public string Name { get; init; } = String.Empty;
			public string OwnerLabel { get; init; } = String.Empty;
			public DateTime ExpiresAt { get; init; }
		}

		private sealed class Snapshot
		{
			public Dictionary<string, Entry> ByHash = new(StringComparer.Ordinal);
		}

		private static volatile Snapshot s_snapshot = new();

		public static IEnumerable<Entry> ActiveTokens => s_snapshot.ByHash.Values;
	}
}
