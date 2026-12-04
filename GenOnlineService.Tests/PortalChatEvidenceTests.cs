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

using GenOnlineService.Portal.Client;
using Xunit;

namespace GenOnlineService.Tests
{
	public class PortalChatEvidenceTests
	{
		private static PortalChatLogLine Line(string text) => new PortalChatLogLine { Conversation = "lobby:77", CreatedAt = new DateTime(2026, 11, 29, 14, 5, 9, DateTimeKind.Utc), Text = text };

		[Fact]
		public void TheReasonNamesTheConversationTheTimeAndTheQuotedLine()
		{
			Assert.Equal("Lobby 77, 2026-11-29 14:05:09 UTC: \"you are bad\"", PortalChatEvidence.Reason(Line("you are bad")));
		}

		[Fact]
		public void ALongLineIsCutToTheHostLimitWithAnEllipsis()
		{
			string reason = PortalChatEvidence.Reason(Line(new string('a', 2000)));

			Assert.Equal(PortalChatEvidence.MaximumReason, reason.Length);
			Assert.EndsWith("a…\"", reason);
			Assert.StartsWith("Lobby 77, 2026-11-29 14:05:09 UTC: \"aaa", reason);
		}

		[Fact]
		public void ALineThatFitsExactlyIsNotCut()
		{
			string head = "Lobby 77, 2026-11-29 14:05:09 UTC: \"";
			string reason = PortalChatEvidence.Reason(Line(new string('a', PortalChatEvidence.MaximumReason - head.Length - 1)));

			Assert.Equal(PortalChatEvidence.MaximumReason, reason.Length);
			Assert.DoesNotContain("…", reason);
		}

		[Fact]
		public void LineBreaksBecomeSpaces()
		{
			Assert.Equal("Lobby 77, 2026-11-29 14:05:09 UTC: \"one two three\"", PortalChatEvidence.Reason(Line("one\r\ntwo\nthree")));
		}

		[Fact]
		public void TheReasonLimitMatchesTheHost()
		{
			Assert.Equal(ModerationManager.MaximumReasonLength, PortalChatEvidence.MaximumReason);
		}
	}
}
