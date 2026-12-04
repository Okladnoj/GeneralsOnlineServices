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

	public static class RuleEventFields
	{

		public const string Provider = "event.sign_in_provider";
		public const string Client = "game.client.id";
		public const string LobbyId = "game.lobby.id";
		public const string MatchId = "game.match.id";
		public const string Won = "game.match.won";
		public const string Desynced = "game.match.desynced";
		public const string DurationS = "game.match.duration_s";
		public const string AnticheatKind = "game.anticheat.kind";
	}

	public sealed record RuleEvent(string Trigger, Int64 UserID, string? Ip, IReadOnlyDictionary<string, object?> Fields)
	{
		public static RuleEvent Of(string trigger, Int64 userID, string? ip = null, params (string Key, object? Value)[] fields) =>
			new RuleEvent(trigger, userID, ip, fields.ToDictionary(f => f.Key, f => f.Value, StringComparer.Ordinal));
	}
}
