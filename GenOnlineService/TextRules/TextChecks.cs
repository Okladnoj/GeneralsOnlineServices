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

	// A reload builds a new set and swaps it in whole
	public sealed class TextRuleSet
	{

		private readonly Lazy<ChatFilterList> m_chatFilter;
		private readonly Lazy<byte[]> m_chatFilterJson;

		public IReadOnlyList<TextTermInfo> Terms { get; }
		public IReadOnlyList<TextTermInfo> Exceptions { get; }
		public TextDecisionTable Table { get; }
		public ChatFilterList ChatFilter => m_chatFilter.Value;
		public byte[] ChatFilterJson => m_chatFilterJson.Value;
	}

	// Word lists and rules live in the database; each copy rebuilds them on the 5 s reload when text_rules.revision changes.
	public static class TextChecks
	{
		private static volatile TextRuleSet? s_current;
	}
}
