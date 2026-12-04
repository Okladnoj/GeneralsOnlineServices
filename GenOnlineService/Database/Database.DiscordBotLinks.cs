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


namespace Database
{
	public enum DiscordBotLinkOutcome
	{
		InUse
	}

	public static class DiscordBotLinks
	{
		// Discord ids are snowflakes, so anything else is a typo, and one above Int64.MaxValue cannot be stored
		public static bool TryParse(string? text, out Int64 discordUserID)
		{
			discordUserID = 0;
			string trimmed = text?.Trim() ?? String.Empty;
			return trimmed.Length is >= 15 and <= 20 && trimmed.All(Char.IsAsciiDigit) && Int64.TryParse(trimmed, out discordUserID) && discordUserID > 0;
		}

		public static async Task<bool> Clear(AppDbContext db, Int64 userID, ModerationActor actor)
		{
			await db.SaveChangesAsync();
			return true;
		}
	}
}
