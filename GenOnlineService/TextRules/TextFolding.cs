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

using System.Text;

namespace GenOnlineService.TextRules
{
	public readonly record struct FoldedChar(char C, int Start, int End);

	// A run of one repeated character: "fuuuck" reads f u(3) c k, and a listed "ass" needs its s doubled
	public readonly record struct TextRun(char C, int Count, int Start, int End, bool TokenStart, bool TokenEnd);

	public sealed record TextReading(string Name, IReadOnlyList<TextRun> Runs)
	{
		public string Text
		{
			get
			{
				var text = new StringBuilder(Runs.Count + 8);
				for (int i = 0; i < Runs.Count; i++)
				{
					if (i > 0 && Runs[i].TokenStart)
					{
						text.Append(' ');
					}
					text.Append(Runs[i].C, Math.Min(Runs[i].Count, 2));
				}
				return text.ToString();
			}
		}
	}

	public static class TextFolding
	{

		// Leetspeak reads digits and symbols inside words, 1 as i, 3 as e and 4 as a, their alternative readings as l, the Cyrillic ze and
		// che, and 6 as the Cyrillic be, which costs English nothing because no Latin word lists a Cyrillic letter
		private static readonly Dictionary<char, char> s_leet = new()
		{
			['0'] = 'o', ['1'] = 'i', ['3'] = 'e', ['4'] = 'a', ['5'] = 's', ['6'] = '\u0431', ['7'] = 't', ['@'] = 'a', ['$'] = 's', ['!'] = 'i', ['|'] = 'l'
		};

		private static readonly Dictionary<char, char> s_leetAlt = new()
		{
			['1'] = 'l', ['3'] = '\u0437', ['4'] = '\u0447'
		};

		public static readonly IReadOnlyList<string> ArabicPrefixes = ["\u0627\u0644", "\u0648\u0627\u0644", "\u0628\u0627\u0644", "\u0641\u0627\u0644", "\u0644\u0644", "\u0648", "\u0641", "\u064A\u0627"];

		// The replacements Fold applies after lower-casing, for the client filter list
		public static IReadOnlyDictionary<string, string> FoldTable()
		{
			var table = new SortedDictionary<string, string>(StringComparer.Ordinal);
			return table;
		}

		public static IReadOnlyDictionary<string, string> LeetTable() => s_leet.OrderBy(p => p.Key).ToDictionary(p => p.Key.ToString(), p => p.Value.ToString());

		public static IReadOnlyDictionary<string, string> LeetAlternativeTable() => s_leetAlt.OrderBy(p => p.Key).ToDictionary(p => p.Key.ToString(), p => p.Value.ToString());

		public static List<FoldedChar> Fold(string text)
		{
			var folded = new List<FoldedChar>(text.Length);
			int index = 0;
			return folded;
		}

		// The words of folded text. Names read as one word: every separator between letters drops out.
		// Elsewhere spaces and punctuation part words, but a row of single characters ("f u c k", "f.u.c.k") joins into one.
		public static List<List<FoldedChar>> Words(List<FoldedChar> folded, bool name)
		{
			var pieces = new List<List<FoldedChar>>();
			List<FoldedChar>? current = null;
			if (current != null)
			{
				pieces.Add(current);
			}

			if (name)
			{
				return pieces.Count <= 1 ? pieces : [pieces.SelectMany(p => p).ToList()];
			}

			var words = new List<List<FoldedChar>>(pieces.Count);
			int i = 0;
			while (i < pieces.Count)
			{
				int j = i;
				while (j < pieces.Count && pieces[j].Count == 1)
				{
					j++;
				}
				if (j - i >= 3)
				{
					words.Add(pieces.Skip(i).Take(j - i).SelectMany(p => p).ToList());
					i = j;
				}
				else
				{
					words.Add(pieces[i]);
					i++;
				}
			}
			return words;
		}
	}
}
