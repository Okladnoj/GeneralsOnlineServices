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

using GenOnlineService.Identity;
using Microsoft.AspNetCore.SignalR;

namespace GenOnlineService.Realtime
{
	// Lobbies, matchmaking and peer networking (sections 5.2, 5.3, 5.6, 6.3, 6.4, 6.6)
	public sealed partial class RealtimeHub
	{
		public const int LobbyNameMaxLength = 140;
		public const int MapNameMaxLength = 255;
		public const int MapPathMaxLength = 512;
		public const int LobbyPasswordMaxLength = 128;
		public const int MinCameraHeight = 100;
		public const int MaxCameraHeight = 1000;

		internal static Failure? CameraHeightFailure(int? height) =>
			height is int value && (value < MinCameraHeight || value > MaxCameraHeight) ? Result.Invalid("settings.max_camera_height") : null;

		// a module scan answer adds at most this many new modules, later scans pick up the rest
		private const int MaxNewModulesPerScan = 256;

		// Reconnects rejoin the lobby group and get the current state and lobby chat; signalling restarts for the unconnected pairs once the new connection's transports arrived
		private async partial Task RestoreLobbyAsync(UserSession session)
		{
			if (session.GetSessionType() != EUserSessionType.GameClient || session.currentLobbyID == -1)
			{
				return;
			}

			Lobby? lobby = m_lobbyManager.GetLobby(session.currentLobbyID);
			if (lobby == null || lobby.GetMemberFromUserID(session.m_UserID) == null)
			{
				return;
			}

			await Groups.AddToGroupAsync(Context.ConnectionId, RealtimeGroups.Lobby(lobby.LobbyID));
			await SendLobbySnapshotAsync(lobby, session.m_UserID);
			session.MarkSignallingResendPending();
			await ResendSignallingIfDueAsync(session);
		}

		private async Task ResendSignallingIfDueAsync(UserSession session)
		{
			if (!session.TakeSignallingResend())
			{
				return;
			}

			Lobby? lobby = m_lobbyManager.GetLobby(session.currentLobbyID);
			if (lobby != null)
			{
				await lobby.ResendSignallingAfterReconnectAsync(session.m_UserID);
			}
		}

		private async Task SendLobbySnapshotAsync(Lobby lobby, Int64 userID)
		{
			await Clients.Caller.LobbyState(new LobbyStateEvent { Lobby = RealtimeLobbies.StateOf(lobby) with { Start = lobby.StartFor(userID) } });
			await SendLobbyHistoryAsync(lobby);
		}

		public Task<Result<Empty>> ReportRegionLatency(ReportRegionLatencyRequest request)
		{
			if (RequireAccess(ESessionAccessType.ServerListReadOnly) is Failure denied)
			{
				return Task.FromResult<Result<Empty>>(denied);
			}
			return Task.FromResult(Result.Success());
		}

		public async Task<Result<Empty>> UnwatchLobbyList(Empty request)
		{
			if (RequireAccess(ESessionAccessType.ServerListReadOnly) is Failure denied)
			{
				return denied;
			}

			LobbyListPublisher.Unwatch(Context.ConnectionId);
			await Groups.RemoveFromGroupAsync(Context.ConnectionId, RealtimeGroups.LobbyList);
			return Result.Success();
		}

		// A lobby handed to another copy is frozen from its final capture on: a change to it, or a join, is refused as a standby refuses it,
		// its members switch with the lobby and send the change again on the new copy
		internal static Failure? MovingRefusal(Lobby? lobby) => lobby?.IsMovingAway == true
			? Result.Fail(GenOnlineService.Rest.RestCodes.ServiceUnavailable, new { What = GenOnlineService.Failover.RealtimeFailover.StandbyWhat })
			: null;

		// While this copy hands over, new lobbies and queue entries belong on the new copy: the caller is refused as a standby refuses and switched there
		private Failure? RefuseWhileHandingOver()
		{
			if (!GenOnlineService.Failover.RealtimeLiveState.Enabled || GenOnlineService.Failover.RealtimeFailover.Current?.Role != GenOnlineService.Failover.FailoverRole.Draining)
			{
				return null;
			}
			return Result.Fail(GenOnlineService.Rest.RestCodes.ServiceUnavailable, new { What = GenOnlineService.Failover.RealtimeFailover.StandbyWhat });
		}

		private static Failure JoinFailure(LobbyMembershipStatus status) => status switch
		{
			LobbyMembershipStatus.NotMatched => Result.Fail(ErrorCodes.LobbyNotMatched),
			LobbyMembershipStatus.AnticheatMismatch => Result.Fail(ErrorCodes.LobbyAnticheatMismatch),
			LobbyMembershipStatus.BuildMismatch => Result.Fail(ErrorCodes.LobbyBuildMismatch),
			LobbyMembershipStatus.PasswordMismatch => Result.Fail(ErrorCodes.LobbyWrongPassword),
			LobbyMembershipStatus.NotInSetup => Result.Fail(ErrorCodes.LobbyNotInSetup),
			LobbyMembershipStatus.AlreadyMember => Result.Fail(ErrorCodes.LobbyAlreadyMember),
			LobbyMembershipStatus.NoOpenSlot => Result.Fail(ErrorCodes.LobbyFull),
			LobbyMembershipStatus.BlockedByOwner => Result.Fail(ErrorCodes.LobbyBlocked),
			LobbyMembershipStatus.Banned => Result.Fail(ErrorCodes.LobbyBanned),
			LobbyMembershipStatus.FriendshipRequired => Result.Fail(ErrorCodes.LobbyFriendsOnly),
			LobbyMembershipStatus.SessionUnavailable => Result.NotFound("session"),
			LobbyMembershipStatus.PreferencesUnavailable => Result.NotFound("user"),
			_ => Result.NotFound("lobby"),
		};

		public async Task<Result<Empty>> LeaveLobby(Empty request)
		{
			if (RequireAccess(ESessionAccessType.Gameplay) is Failure denied)
			{
				return denied;
			}
			return Result.Success();
		}

		// a rename and the access settings are no game terms, so they keep the ready flags and a pending start
		internal static bool ChangesGameTerms(UpdateLobbyRequest request) => request.Map != null
			|| request.Settings?.StartingCash != null || request.Settings?.LimitSuperweapons != null || request.Settings?.MaxCameraHeight != null
			|| request.Settings?.VanillaTeams != null || request.Settings?.AllowObservers != null;

		public const int MapSuggestionNameMax = 64;

		public async Task<Result<Empty>> InviteToLobby(UserRequest request)
		{
			if (RequireAccess(ESessionAccessType.Gameplay) is Failure denied)
			{
				return denied;
			}

			Dictionary<long, (string Name, int Tag)> names;
			// an invisible friend gets no invite and looks offline, as to every friend
			if (GameSessions.Get(request.UserId, EUserSessionType.GameClient) == null || RealtimePresence.StatusOf(request.UserId) == PresenceStatus.Invisible)
			{
				return Result.Fail(ErrorCodes.LobbyInviteOffline);
			}
			return Result.Success();
		}

		public async Task<Result<Empty>> LeaveQueue(Empty request)
		{
			if (RequireAccess(ESessionAccessType.Gameplay) is Failure denied)
			{
				return denied;
			}
			return Result.Success();
		}

		public async Task SetPeerTransports(SetPeerTransportsRequest request)
		{
			if (RequireAccess(ESessionAccessType.Gameplay) != null)
			{
				return;
			}
		}

		// The links of the caller as it measures them, only while the lobby is in setup or countdown
		public async Task ReportLinkHealth(ReportLinkHealthRequest request)
		{
		}

		public Task Signal(RelayRequest request)
		{
			return Task.CompletedTask;
		}

		public async Task MeshCheckResponse(MeshCheckResponseRequest request)
		{
			if (RequireAccess(ESessionAccessType.Gameplay) != null)
			{
				return;
			}
		}

		public Task ProbeResponse(ProbeResponseRequest request)
		{
			return Task.CompletedTask;
		}

		public async Task ModuleScanResponse(ModuleScanResponseRequest request)
		{
			if (RequireAccess(ESessionAccessType.Gameplay) != null || request.ScanId == null)
			{
				return;
			}
			List<AcModuleReport> modulesToFlag = new();
			HashSet<string> seenModules = new(StringComparer.Ordinal);
			int droppedByCap = 0;
		}

		// A report for a match the caller is not in is ignored
		public Task<Result<Empty>> MatchLoaded(MatchLoadedRequest request)
		{
			if (RequireAccess(ESessionAccessType.Gameplay) is Failure denied)
			{
				return Task.FromResult<Result<Empty>>(denied);
			}
			if (!TryParseMatchID(request.MatchId, out UInt64 matchID))
			{
				return Task.FromResult<Result<Empty>>(Result.Invalid("match_id"));
			}
			return Task.FromResult<Result<Empty>>(Result.Success());
		}

		internal static bool TryParseMatchID(string? text, out UInt64 id)
		{
			return UInt64.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out id) && id > 0;
		}

		// the client sends the map's player count as max_players, so a map with more than eight players needs the flag
		internal static Failure? CreateSlotFailure(int maxPlayers, bool twelveSlots) =>
			maxPlayers < 1 || maxPlayers > (twelveSlots ? Lobby.ExtendedSlotCount : Lobby.DefaultSlotCount) ? Result.Invalid("max_players") : null;

		// a map with more start positions than the lobby has slots is never offered in that lobby
		internal static Failure? MapSlotFailure(int mapMaxPlayers, int slotCount) => mapMaxPlayers > slotCount ? Result.Invalid("map.max_players") : null;

		// Keeps a refused request the lobby state does not allow for staff review, once per player, lobby and request, without telling the caller
		private async Task ReportIllegalRequestAsync(Lobby lobby, string request, string detail)
		{
		}

		private static Task<Result<Empty>> Invalid(string field) => Task.FromResult<Result<Empty>>(Result.Invalid(field));

		private static bool IsValidText(string? text, int maxLength) => text != null && text.Length <= maxLength && !text.Contains('\0');

		// A lobby name is shown to others, so it has text after trimming and no control or bidirectional override characters
		private static bool IsValidLobbyName(string? name)
		{
			string? trimmed = name?.Trim();
			return IsValidText(trimmed, LobbyNameMaxLength) && trimmed!.Length > 0
				&& !trimmed.Any(c => Char.IsControl(c) || (c >= '\u202A' && c <= '\u202E') || (c >= '\u2066' && c <= '\u2069'));
		}

		// side, color and start position are game ids, -1 means random
		// Slot fields outside the game's own ranges are refused, the client indexes arrays with them; a null team clears it
		internal static Failure? SlotFieldFailure(int? side, int? color, Optional<int?> team, int? startPosition, string fieldPrefix, int slotCount = Lobby.DefaultSlotCount)
		{
			if (side is int s && !Lobby.IsValidSide(s)) return Result.Invalid(fieldPrefix + "side");
			if (color is int c && !Lobby.IsValidColor(c)) return Result.Invalid(fieldPrefix + "color");
			if (team.HasValue && team.Value is int t && (t < 0 || !Lobby.IsValidTeam(t, slotCount))) return Result.Invalid(fieldPrefix + "team");
			if (startPosition is int p && !Lobby.IsValidStartPosition(p, slotCount)) return Result.Invalid(fieldPrefix + "start_position");
			return null;
		}
	}
}
