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


namespace GenOnlineService.Rest
{
	public static class MatchFeedCodes
	{
		public const string InvalidCursor = "invalid_cursor";
		public const string InvalidParameter = "invalid_parameter";
		public const string UnknownParameter = "unknown_parameter";
		public const string FilterRequiresPlayer = "filter_requires_player";
		public const string FilterRequiresGame = "filter_requires_game";
	}

	// One read of a match feed: the query, and whether the caller sent a cursor
	public sealed record MatchFeedRequest(MatchFeedQuery Query, bool HadCursor);

	public static class MatchFeedArgs
	{
	}
}
