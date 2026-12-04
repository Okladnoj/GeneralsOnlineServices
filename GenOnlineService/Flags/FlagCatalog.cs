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

namespace GenOnlineService.Flags
{
	public sealed class FlagSnapshot
	{
		public static readonly FlagSnapshot Empty = new(0, new Dictionary<string, JsonObject>(StringComparer.Ordinal));

		public int Revision { get; }

		public FlagSnapshot(int revision, IReadOnlyDictionary<string, JsonObject> flags)
		{
			Revision = revision;
		}

		public JsonObject ServiceConfigFor(JsonObject context)
		{
			const string prefix = "client.";
			var root = new JsonObject();
			return root;
		}
	}

	// Reloaded at startup, on publish, on a backplane message and on the reconcile tick (safety net)
	public static class FlagCatalog
	{

		private static volatile FlagSnapshot s_current = FlagSnapshot.Empty;

		public static FlagSnapshot Current => s_current;
	}
}
