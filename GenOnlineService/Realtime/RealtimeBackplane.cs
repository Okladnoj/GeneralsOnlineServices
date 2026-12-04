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


namespace GenOnlineService.Realtime
{

	public sealed record CloseRequest
	{
		public long UserId { get; init; }
		public EUserSessionType? SessionType { get; init; }
		public string? AuthorizationId { get; init; }
		public string Code { get; init; } = String.Empty;
		public bool AllowReconnect { get; init; }
		public ModerationNoticeEvent? Notice { get; init; }

		public static CloseRequest ForUser(Int64 userID, string code, bool allowReconnect, ModerationNoticeEvent? notice = null, EUserSessionType? sessionType = null) =>
			new CloseRequest { UserId = userID, SessionType = sessionType, Code = code, AllowReconnect = allowReconnect, Notice = notice };

		// Only the sessions opened with that sign-in, which never reconnect
		public static CloseRequest ForSignIn(string authorizationID, string code) =>
			new CloseRequest { AuthorizationId = authorizationID, Code = code };
	}

	// Runs close requests on this copy and, with the Redis backplane, publishes them so every other copy closes its own matching sessions
	public static class RealtimeControl
	{
	}
}
