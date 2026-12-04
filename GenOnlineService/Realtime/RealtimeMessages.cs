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

using System.Text.Json.Serialization;

namespace GenOnlineService.Realtime
{
	// Enums travel as snake_case strings

	public enum ClientType { Game, Launcher, Chat }
	public enum PresenceActivity { Lobby, Matchmaking, InGame }
	public enum PresenceStatus { Invisible }
	public enum ModerationAction { NameReset, }
	public enum SlotState { Open, Closed, Player, AiEasy, AiMedium, AiBrutal }
	public enum LobbyType { Custom, QuickMatch }

	public sealed record Empty
	{
		public static readonly Empty Instance = new Empty();
	}

	public sealed record Member
	{
		public long Id { get; init; }
		public string Name { get; init; } = "";

		// "0042": Name#tag is unique, the name alone is not
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string? Tag { get; init; }
	}

	public sealed record ClanRef
	{
	}

	public sealed record FriendMember
	{
		public long Id { get; init; }
		public bool Online { get; init; }
		public PresenceActivity Activity { get; init; }
	}

	public sealed record MapRef
	{
		public string Name { get; init; } = "";
		public string Path { get; init; } = "";
		public bool Official { get; init; }
	}

	public sealed record LobbySettings
	{
		public int StartingCash { get; init; }
		public bool LimitSuperweapons { get; init; }
		public bool VanillaTeams { get; init; }
		public bool TrackStats { get; init; }
		public bool AllowObservers { get; init; }
		public int MaxCameraHeight { get; init; }
	}

	public sealed record BuildIdentity
	{
		public uint ExeCrc { get; init; }
		public uint IniCrc { get; init; }
	}

	public sealed record LobbySummary
	{
		public long Id { get; init; }
	}

	public sealed record NoticeEvent
	{
		public string Code { get; init; } = "";
		public object Params { get; init; } = Empty.Instance;
	}

	public sealed record ModerationNoticeEvent
	{
		public ModerationAction Action { get; init; }
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string? Reason { get; init; }
	}
}
