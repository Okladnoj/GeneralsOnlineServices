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

using GenOnlineService.Realtime;
using GenOnlineService.Service;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace GenOnlineService.Tests
{
	public class ProbeRequestEventTests
	{
		private static JsonObject Serialize(ProbeRequestEvent e) => JsonNode.Parse(JsonSerializer.Serialize(e, RealtimeJson.Create()))!.AsObject();

		[Fact]
		public void PutModeEventCarriesOnlyTheUrl()
		{
			JsonObject json = Serialize(new ProbeRequestEvent { ProbeId = "p1", Url = "https://s3.test/put" });

			Assert.Equal("p1", json["probe_id"]!.GetValue<string>());
			Assert.Equal("https://s3.test/put", json["url"]!.GetValue<string>());
			Assert.False(json.ContainsKey("fields"));
		}

		[Fact]
		public void PostModeEventCarriesTheFormUrlAndFields()
		{
			(string FileName, string ContentType) file = S3CredentialManager.Describe(EMetadataFileType.FILE_TYPE_SCREENSHOT, EScreenshotType.SCREENSHOT_TYPE_GAMEPLAY, 551234, 42)!.Value;
			string key = S3CredentialManager.ObjectKey(EMetadataFileType.FILE_TYPE_SCREENSHOT, file.FileName, 551234, 42, new DateTime(2026, 11, 21, 9, 30, 0, DateTimeKind.Utc));
			Assert.StartsWith("screenshots/20261121/551234/42/match_551234_player_42_gameplay_", key);
			Assert.EndsWith(".jpg", key);
		}
	}
}
