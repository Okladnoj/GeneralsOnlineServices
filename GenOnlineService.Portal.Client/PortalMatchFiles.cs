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

using System.Globalization;
using System.Text.RegularExpressions;

namespace GenOnlineService.Portal.Client
{
	public sealed record PortalShot(PortalMatchFile File, string? Time);

	// One player's files for the match page: the replay and statistics, the two fixed screens and the timed gameplay probes
	public sealed record PortalPlayerFiles(PortalMatchFile? Replay, PortalMatchFile? Stats, PortalShot? LoadScreen, PortalShot? ScoreScreen, IReadOnlyList<PortalShot> Probes, IReadOnlyList<PortalMatchFile> Other)
	{
		public bool Any => Replay != null || Stats != null || LoadScreen != null || ScoreScreen != null || Probes.Count > 0 || Other.Count > 0;
	}

	public static class PortalMatchFiles
	{
		// the service names a screenshot match_<match>_player_<user>_<kind>_<hour>_<minute>.jpg (UTC); the kind of a gameplay probe is configurable
		private static readonly Regex s_screenshot = new(@"_player_\d+_(?<kind>.+)_(?<hour>\d{1,2})_(?<minute>\d{1,2})\.jpe?g$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

		public static PortalPlayerFiles Group(IEnumerable<PortalMatchFile> files)
		{
			PortalMatchFile? replay = null, stats = null;
			PortalShot? load = null, score = null;
			var probes = new List<PortalShot>();
			var other = new List<PortalMatchFile>();
			foreach (PortalMatchFile file in files)
			{
				switch (file.Type.Replace("_", "").ToLowerInvariant())
				{
					case "replay":
						replay ??= file;
						break;
					case "stats":
						stats ??= file;
						break;
					case "screenshot":
						PortalShot shot = Shot(file, out string kind);
						if (kind == "loadscreen")
						{
							load ??= shot;
						}
						else if (kind == "scorescreen")
						{
							score ??= shot;
						}
						else
						{
							probes.Add(shot);
						}
						break;
					default:
						other.Add(file);
						break;
				}
			}
			return new PortalPlayerFiles(replay, stats, load, score, probes.OrderBy(p => p.Time, StringComparer.Ordinal).ToList(), other);
		}

		private static PortalShot Shot(PortalMatchFile file, out string kind)
		{
			Match match = s_screenshot.Match(file.Name);
			if (!match.Success)
			{
				kind = "";
				return new PortalShot(file, null);
			}
			kind = match.Groups["kind"].Value.ToLowerInvariant();
			string time = int.Parse(match.Groups["hour"].Value, CultureInfo.InvariantCulture).ToString("00", CultureInfo.InvariantCulture)
				+ ":" + int.Parse(match.Groups["minute"].Value, CultureInfo.InvariantCulture).ToString("00", CultureInfo.InvariantCulture);
			return new PortalShot(file, time);
		}
	}
}
