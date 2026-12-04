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

namespace GenOnlineService
{
	// The requested tables and their accepted values live in the deployment config, so the public repository does not show which data staff check
	public static partial class AntiCheatDataRules
	{
		private static readonly ILogger s_log = AppLog.For(typeof(AntiCheatDataRules));

		public const string ConfigSection = "AntiCheat:ContentTables";
		public const int MaxReasonLength = 256;
		private const int MaxArchiveNameLength = 64;

		private static volatile IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlySet<uint>>> s_known = new Dictionary<string, IReadOnlyDictionary<string, IReadOnlySet<uint>>>(StringComparer.Ordinal);

		[GeneratedRegex("^[A-Za-z0-9_.-]{1,64}$")]
		private static partial Regex TableName();

		// AntiCheat:ContentTables:<game>:<table> is a list of decimal or 0x hex values
		public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlySet<uint>>> Parse(IConfiguration config, List<string> errors)
		{
			Dictionary<string, IReadOnlyDictionary<string, IReadOnlySet<uint>>> result = new(StringComparer.Ordinal);
			foreach (IConfigurationSection game in config.GetSection(ConfigSection).GetChildren())
			{
				if (game.Key == ClientGames.None || !ClientGames.All.Contains(game.Key))
				{
					errors.Add($"{ConfigSection}:{game.Key} names no known game.");
					continue;
				}

				Dictionary<string, IReadOnlySet<uint>> tables = new(StringComparer.Ordinal);
				foreach (IConfigurationSection table in game.GetChildren())
				{
					if (!TableName().IsMatch(table.Key))
					{
						errors.Add($"{ConfigSection}:{game.Key}:{table.Key} is not a valid table name.");
						continue;
					}

					HashSet<uint> values = new();
					foreach (IConfigurationSection entry in table.GetChildren())
					{
						string text = (entry.Value ?? String.Empty).Trim();
						bool hex = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
						if (!UInt32.TryParse(hex ? text[2..] : text, hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, CultureInfo.InvariantCulture, out uint value))
						{
							errors.Add($"{ConfigSection}:{game.Key}:{table.Key}:{entry.Key} is not a decimal or 0x hex value.");
							continue;
						}
						values.Add(value);
					}
					if (values.Count > 0)
					{
						tables[table.Key] = values;
					}
				}
				result[game.Key] = tables;
			}
			return result;
		}

		public static bool Configure(IConfiguration config)
		{
			List<string> errors = new();
			IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlySet<uint>>> known = Parse(config, errors);
			if (errors.Count > 0)
			{
				foreach (string error in errors)
				{
					s_log.LogCritical("{Problem}", error);
				}
				return false;
			}

			s_known = known;
			return true;
		}

		public static IReadOnlyList<string> Tables(string game) => Tables(s_known, game);

		// Only tables with accepted values are requested
		public static IReadOnlyList<string> Tables(IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlySet<uint>>> known, string game)
			=> known.TryGetValue(game, out IReadOnlyDictionary<string, IReadOnlySet<uint>>? tables) ? tables.Keys.Order(StringComparer.Ordinal).ToList() : Array.Empty<string>();

		public static string? Finding(string game, IReadOnlyDictionary<string, uint>? hashes, IReadOnlyList<string>? archives) => Finding(s_known, game, hashes, archives);

		// A table the client does not report raises nothing, since an older client or a failed table request sends no value
		public static string? Finding(IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlySet<uint>>> known, string game, IReadOnlyDictionary<string, uint>? hashes, IReadOnlyList<string>? archives)
		{
			if (hashes == null || !known.TryGetValue(game, out IReadOnlyDictionary<string, IReadOnlySet<uint>>? tables))
			{
				return null;
			}

			List<string> unknown = tables
				.Where(t => hashes.TryGetValue(t.Key, out uint value) && !t.Value.Contains(value))
				.OrderBy(t => t.Key, StringComparer.Ordinal)
				.Select(t => $"{t.Key} 0x{hashes[t.Key]:X8}")
				.ToList();
			if (unknown.Count == 0)
			{
				return null;
			}

			string reason = "Unknown content tables: " + String.Join(", ", unknown);
			List<string> names = (archives ?? Array.Empty<string>())
				.Select(a => TextSanitizer.Clean(a?.Trim(), MaxArchiveNameLength))
				.Where(a => a.Length > 0)
				.ToList();
			if (names.Count > 0)
			{
				reason += ", game folder archives: " + String.Join(", ", names);
			}
			return reason.Length <= MaxReasonLength ? reason : reason[..(MaxReasonLength - 3)] + "...";
		}
	}
}
