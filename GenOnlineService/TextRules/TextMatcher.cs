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

namespace GenOnlineService.TextRules
{
	public sealed record TextTermInfo(Int64 ID, string Term, string Language, string Category, string Severity, string Match, bool Exception = false, string? Level = null, string Source = "");

	public sealed record TextHit(TextTermInfo Term, string Reading, int Start, int End);

	// Aho-Corasick over the runs of a reading, built once per word list. A key is the run characters of a listed word,
	// words apart by one space; every run of the key needs as many repeats in the text as the word has (at most two).
	public sealed class TextMatcher
	{

		public void Add(TextTermInfo info, TextReading key, bool wholeWord)
		{
			if (key.Runs.Count == 0)
			{
				return;
			}
			var chars = new List<char>(key.Runs.Count + 4);
			var counts = new List<int>(key.Runs.Count + 4);

			int node = 0;
		}

		public void Build()
		{
			var queue = new Queue<int>();
		}

		public List<TextHit> Find(TextReading reading)
		{
			IReadOnlyList<TextRun> runs = reading.Runs;
			var stream = new List<char>(runs.Count + 8);
			var runAt = new List<int>(runs.Count + 8);
			int node = 0;
			var hits = new List<TextHit>();
			return hits;
		}
	}
}
