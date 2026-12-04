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
	// A listed word as the client matcher reads it: text is folded and carries the repeats of the word, match is word, anywhere or literal,
	// level is the filter setting that turns it on
	public sealed record ChatFilterTerm(string Text, string Match, string Language, string Level);

	// An exception takes the level of the most severe listed word it covers, extreme when it covers none, so it applies from that setting up
	public sealed record ChatFilterException(string Text, string Level);

	// The tables a client applies to inbound text: fold maps a lower-cased character to its replacement, leet reads digits and symbols
	// inside words, leet_alt is the second reading of a 1, and arabic_prefixes may sit before a whole Arabic word
	public sealed record ChatFilterFold(IReadOnlyDictionary<string, string> Map, IReadOnlyDictionary<string, string> Leet, IReadOnlyDictionary<string, string> LeetAlt, IReadOnlyList<string> ArabicPrefixes);

	// The words of the filter rules of chat for the players who turn the chat filter on, served without sign-in because the list holds no
	// player data and the retail clients carry word lists of their own
	public sealed record ChatFilterList(string Revision, ChatFilterFold Fold, IReadOnlyList<ChatFilterTerm> Terms, IReadOnlyList<ChatFilterException> Exceptions)
	{
	}
}
