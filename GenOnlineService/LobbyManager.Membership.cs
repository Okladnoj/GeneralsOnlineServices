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


namespace GenOnlineService;

public enum LobbyMembershipStatus
{
	Success,
	ActorNotMember,
	ActorNotHost,
	NotMatched,
	AnticheatMismatch,
	SessionUnavailable,
	PasswordMismatch,
	NotInSetup,
	AlreadyMember,
	NoOpenSlot,
	BlockedByOwner,
	FriendshipRequired,
	PreferencesUnavailable,
	BuildMismatch,
	Banned
}

public sealed record JoinLobbyCommand(long LobbyID, long UserID, EUserSessionType SessionType,
	ushort PreferredPort, bool HasMap, string? Password, GameBuild Build);
public sealed record LeaveLobbyCommand(long LobbyID, long UserID, EUserSessionType SessionType);
public sealed record LobbyInviteEntry(string Id, DateTime Expires);

public sealed record KickLobbyMemberCommand(long LobbyID, long ActorUserID, long? TargetUserID, bool Ban = false);
public sealed record JoinLobbyResult(LobbyMembershipStatus Status, string TurnUsername = "", string TurnToken = "");

public partial class LobbyManager
{

	internal async Task RemoveMatchmakingMemberAsync(Lobby lobby, LobbyMember member, bool sendPeerTeardown = false)
	{
	}

}
