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

namespace GenOnlineService.Portal.Client
{
	// The reason a sanction from the chat log starts with, which staff can edit before sending
	public static class PortalChatEvidence
	{
		// The host refuses a longer sanction reason, and PortalChatEvidenceTests keeps it equal to ModerationManager.MaximumReasonLength
		public const int MaximumReason = 512;

		public static string Reason(PortalChatLogLine line)
		{
			string head = PortalWords.Conversation(line.Conversation) + ", " + line.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC: \"";
			string text = line.Text.ReplaceLineEndings(" ");
			if (head.Length + text.Length + 1 <= MaximumReason)
			{
				return head + text + "\"";
			}
			int keep = Math.Max(0, MaximumReason - head.Length - 2);
			// A cut between the halves of a surrogate pair leaves a broken character
			if (keep > 0 && char.IsHighSurrogate(text[keep - 1]))
			{
				keep--;
			}
			return head + text[..keep] + "…\"";
		}
	}
}
