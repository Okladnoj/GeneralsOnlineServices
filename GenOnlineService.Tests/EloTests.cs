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

using GenOnlineService;
using Xunit;

namespace GenOnlineService.Tests
{
	public class EloTests
	{
		[Theory]
		[InlineData(1000, 0, true, 1000, 0, false, 20, -20)]
		[InlineData(1000, 25, true, 1000, 25, false, 15, -15)]
		[InlineData(1000, 19, true, 1000, 25, false, 20, -20)]
		[InlineData(1000, 20, true, 1000, 25, false, 15, -15)]
		[InlineData(1200, 30, true, 1000, 5, false, 10, -10)]
		[InlineData(1200, 30, false, 1000, 5, true, -30, 30)]
		[InlineData(1000, 25, false, 1000, 25, false, -15, -15)]
		public void AOneVsOneUsesTheSharedKAndTheWinFlagOfEachSide(int ratingA, int gamesA, bool wonA, int ratingB, int gamesB, bool wonB, int changeA, int changeB)
		{
			var a = new EloData(ratingA, gamesA);
			var b = new EloData(ratingB, gamesB);

			Elo.ApplyResult(a, b, wonA, wonB);

			Assert.Equal(ratingA + changeA, a.Rating);
			Assert.Equal(ratingB + changeB, b.Rating);
		}

		[Fact]
		public void OnlyAOneVsOneOfTwoSidesIsRated()
		{
			MatchdataMemberModel Player(long id, int team) => new MatchdataMemberModel { user_id = id, team = team };

			Assert.True(Elo.IsOneVsOne(new[] { Player(1, -1), Player(2, -1) }));
			Assert.True(Elo.IsOneVsOne(new[] { Player(1, 0), Player(2, 1) }));
			Assert.False(Elo.IsOneVsOne(new[] { Player(1, 0), Player(2, 0) }));
			Assert.False(Elo.IsOneVsOne(new[] { Player(1, 0), Player(2, 1), Player(3, 1) }));
			Assert.False(Elo.IsOneVsOne(new[] { Player(1, -1) }));
		}
	}
}
