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
	public static class ClientFeatures
	{

		// The lobby side of an observer seat, PLAYERTEMPLATE_OBSERVER in the game
		public const int ObserverSide = -2;

		private static volatile IReadOnlyDictionary<string, string[]> s_featuresByRole = new Dictionary<string, string[]>(StringComparer.Ordinal);

		// Every copy sees the same role change on its own reload, so each sends only to the session groups of its own connections and no connection hears it twice
		public static void PublishChanges(RoleCatalog beforeCatalog, IReadOnlyDictionary<Int64, HashSet<string>> before, RoleCatalog afterCatalog, IReadOnlyDictionary<Int64, HashSet<string>> after)
		{
		}
	}
}
