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
	public class PortalMatchFilesTests
	{
		[Theory]
		[InlineData(-1, "zerohour", "Random")]
		[InlineData(1, "zerohour", "Observer")]
		[InlineData(2, "zerohour", "USA")]
		[InlineData(5, "zerohour", "Superweapon General")]
		[InlineData(6, "zerohour", "Laser General")]
		[InlineData(13, "zerohour", "Stealth General")]
		[InlineData(4, "generals", "GLA")]
		[InlineData(5, "generals", "Side 5")]
		[InlineData(99, "zerohour", "Side 99")]
		[InlineData(3, null, "China")]
		public void SideIndexesGetTheArmyNameOfTheGame(int side, string? game, string expected)
		{
			Assert.Equal(expected, PortalText.Side(side, game));
		}

		private static PortalMatchFile Shot(string name) => new() { Name = name, Type = "screenshot", Url = "https://cdn/" + name };

		[Fact]
		public void FilesGroupIntoReplayScreensAndTimedProbes()
		{
			PortalPlayerFiles files = PortalMatchFiles.Group(
			[
				Shot("match_7_player_9_gameplay_20_31.jpg"),
				Shot("match_7_player_9_gameplay_9_05.jpg"),
				Shot("match_7_player_9_loadscreen_20_1.jpg"),
				Shot("match_7_player_9_scorescreen_21_40.jpg"),
				Shot("match_7_player_9_customkey_20_45.jpg"),
				new PortalMatchFile { Name = "match_7_player_9.rep", Type = "replay", Url = "https://cdn/r" },
				new PortalMatchFile { Name = "match_7_player_9.stats.json.gz", Type = "stats" },
				new PortalMatchFile { Name = "x.bin", Type = "unknown" }
			]);

			Assert.Equal("match_7_player_9.rep", files.Replay!.Name);
			Assert.Equal("match_7_player_9.stats.json.gz", files.Stats!.Name);
			Assert.Equal("20:01", files.LoadScreen!.Time);
			Assert.Equal("21:40", files.ScoreScreen!.Time);
			Assert.Equal(["09:05", "20:31", "20:45"], files.Probes.Select(p => p.Time));
			Assert.Single(files.Other);
			Assert.True(files.Any);
			Assert.False(PortalMatchFiles.Group([]).Any);
		}

		[Fact]
		public void AScreenshotWithAnUnknownNameKeepsNoTime()
		{
			PortalPlayerFiles files = PortalMatchFiles.Group([Shot("odd.jpg")]);

			Assert.Null(Assert.Single(files.Probes).Time);
		}
	}
}
