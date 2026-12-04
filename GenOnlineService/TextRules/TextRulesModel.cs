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
	public static class TextKinds
	{
		public const string DisplayName = "display_name";
		public const string LobbyName = "lobby_name";
		public const string Chat = "chat";

		public static readonly IReadOnlyList<string> All = [DisplayName, LobbyName, Chat];

		public static bool IsKnown(string? kind) => kind != null && All.Contains(kind, StringComparer.Ordinal);
	}

	public static class TextCategories
	{
		public const string Slur = "slur";
		public const string Sexual = "sexual";
		public const string Profanity = "profanity";
		public const string Insult = "insult";

		public const string Impersonation = "impersonation";

		public const string Reserved = "reserved";

		// Name only categories: they count apart from the block and flag counts the rules read
		public static bool IsNameOnly(string category) => category is Impersonation or Reserved;
	}

	// How much of the chat filter list a client turns on, its level and every level below it, with no level for the name only categories
	public static class TextLevels
	{
		public const string Extreme = "extreme";
		public const string Standard = "standard";

		public static int Rank(string level) => level == Extreme ? 0 : level == Standard ? 1 : 2;
	}

	public static class TextSeverities
	{
		public const string Block = "block";
		public const string Flag = "flag";
	}

	public static class TextMatchModes
	{
		public const string Word = "word";

		// Lower-cased text contains the lower-cased word, no other folding
		public const string Literal = "literal";
	}

	// Block refuses the text, flag accepts it and tells the automated rules, and a chat flag also puts the words on the filter list
	public static class TextOutcomes
	{
		public const string Allow = "allow";
		public const string Flag = "flag";
		public const string Block = "block";

		public static readonly IReadOnlyList<string> All = [Allow, Flag, Block];

		public static int Strength(string outcome) => outcome == Block ? 2 : outcome == Flag ? 1 : 0;
	}

	public static class TextRuleSources
	{
		public const string Staff = "staff";
	}
}
