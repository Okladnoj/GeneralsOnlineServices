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


namespace GenOnlineService.Rules
{
	public static class RuleTriggers
	{
		public const string SignIn = "sign_in";
		public const string GameSession = "game_session";
		public const string LobbyJoin = "lobby_join";
		public const string MatchResult = "match_result";
		public const string AnticheatReport = "anticheat_report";
	}

	public static class RuleReviewStates
	{
		public const string None = "none";
		public const string Pending = "pending";
		public const string Reviewed = "reviewed";
		public const string Dismissed = "dismissed";
	}

	public static class RuleOutcomes
	{
		public const string Watched = "watched";
	}
}
