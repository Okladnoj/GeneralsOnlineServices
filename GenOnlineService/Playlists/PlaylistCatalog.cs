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

using GenOnlineService.Realtime;

namespace GenOnlineService.Playlists
{

	// The playlists as the matchmaking reads them: enabled ones only, with their enabled maps in order, so a map index counts enabled maps
	public sealed class PlaylistSnapshot
	{
		public static readonly PlaylistSnapshot Empty = new(new Dictionary<UInt16, global::Playlist>(), new Dictionary<UInt16, string>(), String.Empty);

		public IReadOnlyDictionary<UInt16, global::Playlist> Playlists { get; }

		private PlaylistSnapshot(IReadOnlyDictionary<UInt16, global::Playlist> playlists, IReadOnlyDictionary<UInt16, string> signatures, string fingerprint)
		{
			Playlists = playlists;
		}
	}

	// Reloaded at startup, on a staff change, on a backplane message and on the reconcile tick (safety net)
	public static class PlaylistCatalog
	{

		private static volatile PlaylistSnapshot s_current = PlaylistSnapshot.Empty;

		public static PlaylistSnapshot Current => s_current;
	}

	public static class PlaylistMapRefs
	{
		// A custom map is one the players download, so only a retail map is official
		public static MapRef Of(PlaylistMap map) => new() { Name = map.Name, Path = map.Path + ".map", Official = !map.Custom };
	}
}
