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

using System.Reflection;
using GenOnlineService.Portal.Client;
using GenOnlineService.Rest;
using Xunit;

namespace GenOnlineService.Tests
{
	public class AuditLogPageTests
	{
		private static List<AuditLogEntry> Newest(int count) => Enumerable.Range(0, count).Select(i => new AuditLogEntry { ID = 1000 - i }).ToList();

		[Fact]
		public void AnOffsetPageShowsItsRowsAndSeesTheNextPageFromTheExtraRow()
		{
			(List<AuditLogEntry> rows, bool hasNext) = AuditEventsController.Slice(Newest(2 * 25 + 1), new OffsetPage(2, 25));

			Assert.Equal(Enumerable.Range(0, 25).Select(i => 1000L - 25 - i), rows.Select(r => r.ID));
			Assert.True(hasNext);
		}

		[Fact]
		public void TheLastOffsetPageHasNoNextPage()
		{
			(List<AuditLogEntry> rows, bool hasNext) = AuditEventsController.Slice(Newest(30), new OffsetPage(2, 25));

			Assert.Equal(5, rows.Count);
			Assert.False(hasNext);
		}

		[Fact]
		public void OffsetPagesStopAtTheRowLimit()
		{
			int perPage = 100;
			int lastPage = AuditEventsController.MaximumOffsetRows / perPage;
			(List<AuditLogEntry> rows, bool hasNext) = AuditEventsController.Slice(Newest(AuditEventsController.MaximumOffsetRows + 1), new OffsetPage(lastPage, perPage));

			Assert.Equal(perPage, rows.Count);
			Assert.False(hasNext);
		}

		[Fact]
		public void EveryModerationActionHasWordsAndAFilterEntry()
		{
			List<string> actions = typeof(ModerationActions).GetFields(BindingFlags.Public | BindingFlags.Static)
				.Where(f => f.IsLiteral && f.FieldType == typeof(string))
				.Select(f => (string)f.GetRawConstantValue()!)
				.ToList();

			Assert.NotEmpty(actions);
			Assert.All(actions, action =>
			{
				Assert.Contains(action, PortalAuditActions.All);
				Assert.NotEqual(action, PortalAuditActions.LabelOf(action));
			});
			Assert.Equal("Case opened", PortalAuditActions.LabelOf(ModerationActions.CaseView));
		}
	}
}
