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

using BlazorBlueprint.Primitives.DataGrid;
using GenOnlineService.Portal.Client;
using GenOnlineService.Rest;
using Xunit;

namespace GenOnlineService.Tests
{
	public class PortalGridTests
	{
		[Fact]
		public void ACountedListReportsTheHostTotal()
		{
			DataGridResult<int> result = PortalGrid.Result(25, 25, new PortalPage<int>([1, 2, 3], 1234, true));
			Assert.Equal(1234, result.TotalItemCount);
			Assert.Equal([1, 2, 3], result.Items);
		}

		[Fact]
		public void AnUncountedListGrowsByOnePageWhileTheHostReportsANextPage()
		{
			Assert.Equal(75, PortalGrid.Result(25, 25, new PortalPage<int>(Enumerable.Range(0, 25).ToList(), null, true)).TotalItemCount);
			Assert.Equal(30, PortalGrid.Result(25, 25, new PortalPage<int>(Enumerable.Range(0, 5).ToList(), null, false)).TotalItemCount);
		}

		[Fact]
		public void AFailedReadKeepsTheRowsBeforeTheStart()
		{
			DataGridResult<int> result = PortalGrid.Result<int>(50, 25, null);
			Assert.Empty(result.Items);
			Assert.Equal(50, result.TotalItemCount);
		}

		[Fact]
		public void ATotalBelowTheRowsSeenNeverHidesAPage()
		{
			Assert.Equal(30, PortalGrid.Result(25, 25, new PortalPage<int>(Enumerable.Range(0, 5).ToList(), 10, false)).TotalItemCount);
		}

		[Fact]
		public void TheGridAsksForTheDefaultPageWhenNoCountIsGiven()
		{
			Assert.Equal(PortalGrid.PageSize, PortalGrid.CountOf(new DataGridRequest()));
			Assert.All(PortalGrid.PageSizes, size => Assert.InRange(size, 1, OffsetPage.MaxPerPage));
		}

		[Theory]
		[InlineData(1, 1, "1")]
		[InlineData(3, 7, "1 2 3 4 5 6 7")]
		[InlineData(1, 28, "1 2 3 4 5 … 28")]
		[InlineData(4, 28, "1 2 3 4 5 … 28")]
		[InlineData(5, 28, "1 … 4 5 6 … 28")]
		[InlineData(24, 28, "1 … 23 24 25 … 28")]
		[InlineData(25, 28, "1 … 24 25 26 27 28")]
		[InlineData(28, 28, "1 … 24 25 26 27 28")]
		[InlineData(4, 8, "1 2 3 4 5 … 8")]
		[InlineData(5, 8, "1 … 4 5 6 7 8")]
		[InlineData(99, 28, "1 … 24 25 26 27 28")]
		public void ThePagerShowsTheFirstTheLastAndThePagesAroundTheCurrentOne(int current, int pages, string expected)
		{
			Assert.Equal(expected, String.Join(" ", PortalGrid.PageWindow(current, pages).Select(page => page?.ToString() ?? "…")));
		}

		[Fact]
		public void ThePagerKeepsOneWidthOnALongList()
		{
			Assert.All(Enumerable.Range(1, 28), current => Assert.Equal(7, PortalGrid.PageWindow(current, 28).Count));
			Assert.Empty(PortalGrid.PageWindow(1, 0));
		}

		[Fact]
		public void TheRangeNamesTheRowsOnScreen()
		{
			Assert.Equal("Showing 26-50 of 687", PortalGrid.Showing(2, 25, 25, 687, true));
			Assert.Equal("Showing 1,001-1,025 of 10,000+", PortalGrid.Showing(41, 25, 25, null, true, "10,000+"));
			Assert.Equal("Showing 26-30 of 30", PortalGrid.Showing(2, 25, 5, null, false));
			Assert.Equal("", PortalGrid.Showing(1, 25, 0, 0, false));
		}

		[Fact]
		public void TheCountAboveTheListHoldsOnlyTheTotal()
		{
			Assert.Equal("687 words", PortalGrid.Summary(2, 25, 25, 687, true, "word", "words"));
			Assert.Equal("1 word", PortalGrid.Summary(1, 25, 1, 1, false, "word", "words"));
			Assert.Equal("", PortalGrid.Summary(1, 25, 0, 0, false, "word", "words"));
			Assert.Equal("", PortalGrid.Summary(1, 25, 0, null, false, "word", "words"));
			Assert.Equal("12 appeals", PortalGrid.Summary(1, 25, 12, null, false, "appeal", "appeals"));
			Assert.Equal("Page 3", PortalGrid.Summary(3, 25, 25, null, true, "appeal", "appeals"));
			Assert.Equal("10,000+ players", PortalGrid.Summary(1, 25, 25, null, true, "player", "players", "10,000+"));
		}

		[Fact]
		public void ThePortalCapsMatchTheHostCaps()
		{
			Assert.Equal(Database.StaffInspection.MaximumRows, PortalLimits.InspectionRows);
			Assert.Equal(Database.StaffInspection.MaximumDuplicates, PortalLimits.Duplicates);
			Assert.Equal(CaseActions.PriorCasesShown, PortalLimits.PriorCases);
			Assert.Equal(Database.IdentifierAccounts.MaximumMatches, PortalLimits.InvestigationMatches);
		}
	}
}
