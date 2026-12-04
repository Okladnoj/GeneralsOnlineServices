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
	public class PortalRuleMatchQueryTests
	{
		[Fact]
		public void RuleHitsOfAPlayerFilterByThePlayerIdInEveryReviewState()
		{
			Assert.Equal("/admin/rule-hits?player=42&review=all", PortalRoutes.RuleMatchesOfPlayer(42));
		}

		[Fact]
		public void RuleHitsOfARuleKeepTheirLink()
		{
			Assert.Equal("/admin/rule-hits?rule=7", PortalRoutes.RuleMatchesOf(7));
		}

		[Fact]
		public void ApiQueryWithoutAPlayerSendsNoUserId()
		{
			Assert.Equal("review=pending&rule_id=7", new PortalRuleMatchQuery { Review = "pending", RuleId = 7 }.ToApiQuery());
		}

		[Fact]
		public void ApiQueryWithAPlayerSendsTheUserId()
		{
			PortalRuleMatchQuery query = new PortalRuleMatchQuery { PlayerId = 42, Trigger = "chat", Outcome = "flagged" };
			Assert.Equal("review=all&user_id=42&trigger=chat&outcome=flagged", query.ToApiQuery());
		}
	}
}
