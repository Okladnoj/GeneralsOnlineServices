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

using Amazon.S3.Model;
using Discord;
using GenOnlineService.Realtime;
using Microsoft.EntityFrameworkCore;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace GenOnlineService
{
	internal static class FullMeshCheckProtocol
	{
		// TODO: Remove the zero-valued response compatibility path when legacy
		// clients are no longer supported.
		internal static bool IsLegacyResponse(WebSocketMessage_FullMeshConnectivityCheckResponseFromUser response)
		{
			return response.mesh_check_id == 0 && response.attempt == 0;
		}

		internal static bool MatchesCurrentAttempt(
			WebSocketMessage_FullMeshConnectivityCheckResponseFromUser response,
			Int64 currentCheckID,
			int currentAttempt)
		{
			return IsLegacyResponse(response)
				? currentAttempt == 1
				: response.mesh_check_id == currentCheckID && response.attempt == currentAttempt;
		}

		internal static bool ShouldRetry(bool meshComplete, bool hasLegacyResponse, int currentAttempt, int maxAttempts)
		{
			// TODO: Remove legacy retry suppression together with the legacy response path.
			return !meshComplete && !hasLegacyResponse && currentAttempt < maxAttempts;
		}

		internal static bool ShouldRetry(bool meshComplete, int currentAttempt, int maxAttempts)
		{
			return !meshComplete && currentAttempt < maxAttempts;
		}
	}

	internal static class FullMeshCheckSettings
	{
		// how long an attempt waits for every connection before judging it
		internal static int AttemptWindowMS => Get("full_mesh_check_attempt_window_ms", 8000);

		// how often an incomplete attempt asks members for a fresh snapshot
		internal static int SnapshotIntervalMS => Get("full_mesh_check_snapshot_interval_ms", 1000);

		// time given to re-signalled connections before the next attempt
		internal static int RetryDelayMS => Get("full_mesh_check_retry_delay_ms", 3000);
		internal static int AttemptWindowMs => Get("full_mesh_check_attempt_window_ms", 8000);

		internal static int SnapshotIntervalMs => Get("full_mesh_check_snapshot_interval_ms", 1000);

		internal static int RetryDelayMs => Get("full_mesh_check_retry_delay_ms", 3000);

		internal static int MaxAttempts => Get("full_mesh_check_max_attempts", 2);

		// upper bound for a whole check, used as the clients' setup timeout
		internal static int MaxDurationMS => (AttemptWindowMS * MaxAttempts) + (RetryDelayMS * (MaxAttempts - 1));

		internal static int MaxDurationMs => (AttemptWindowMs * MaxAttempts) + (RetryDelayMs * (MaxAttempts - 1));

		private static int Get(string key, int defaultValue)
		{
			int value = Program.g_Config?.GetSection("Core").GetValue(key, defaultValue) ?? defaultValue;
			return value > 0 ? value : defaultValue;
		}
	}

	public partial class Lobby
	{
		private static readonly ILogger s_log = AppLog.For(typeof(Lobby));

		// The clock of the handover signalling grace and the game connection StartSignalling goes to, replaced by tests
		internal TimeProvider Clock { get; set; } = TimeProvider.System;

		public Int64 LobbyID { get; private set; } = -1;
		public Int64 Owner { get; private set; } = -1;
		public string Name { get; private set; } = "";
		public ELobbyState State { get; private set; } = ELobbyState.UNKNOWN;
		public string MapName { get; private set; } = "";
		public string MapPath { get; private set; } = "";

		// the map path exactly as the host sent it, the service never rewrites what clients see
		public string MapPathWire { get; private set; } = "";
		public bool IsMapOfficial { get; private set; } = false;
		public UInt64 MatchID { get; private set; } = 0;

		public DateTime TimeCreated { get; private set; } = DateTime.UtcNow;

		// Only written while holding m_LobbyGate; read lock-free by the per-tick early-out in
		// ProcessPendingFullMeshConnectivityChecks, hence the backing field + Volatile access.
		private bool m_PendingFullMeshConnectivityChecks = false;

		[JsonIgnore]
		public bool PendingFullMeshConnectivityChecks
		{
			get => Volatile.Read(ref m_PendingFullMeshConnectivityChecks);
			private set => Volatile.Write(ref m_PendingFullMeshConnectivityChecks, value);
		}

		[JsonIgnore]
		public Int64 TimeStartFullMeshChecks { get; private set; } = -1;

		// Single per-lobby exclusive gate for every mutation of this lobby's Members/Owner, slot
		// state/fields, ready state, and mesh-check state. Everything that used to be split across
		// g_SlotLock (slots) and m_FullMeshCheckLock (mesh-check fields) now goes through this one
		// SemaphoreSlim, so there is exactly one lock to reason about and no lock-ordering hazard
		// between the two. It is NOT reentrant: a callback passed to RunExclusiveAsync must never
		// call back into RunExclusiveAsync on this same lobby, or it will deadlock - callers that are
		// already inside a callback (e.g. DoHostMigration, called from RemoveMember's callback) must
		// mutate state directly instead. Sending a websocket message from inside a callback is safe:
		// QueueWebsocketSend only enqueues bytes onto an in-memory bounded channel (a non-blocking
		// TryWrite) - it never performs real network I/O itself, so it cannot block while the gate is
		// held.
		private readonly SemaphoreSlim m_LobbyGate = new SemaphoreSlim(1, 1);

#if DEBUG
		// Debug-only reentrancy guard. AsyncLocal flows through the awaited async chain (and into
		// fire-and-forget children too, since ExecutionContext is captured when they're created), so
		// a callback that calls back into RunExclusiveAsync on this same lobby - the exact bug class
		// HOST_ACTION_KICK_USER hit - throws immediately here instead of deadlocking (if awaited) or
		// silently racing (if not). Cheap enough to leave on for tests; compiled out of Release.
		private readonly AsyncLocal<bool> m_bGateHeldInThisFlow = new();
#endif

		public async Task RunExclusiveAsync(Func<Task> action)
		{
#if DEBUG
			if (m_bGateHeldInThisFlow.Value)
			{
				throw new InvalidOperationException(
					$"Lobby {LobbyID}: RunExclusiveAsync was re-entered on the same lobby within the same async flow. " +
					"This gate is not reentrant and a nested call would deadlock (or race, if not awaited) in Release.");
			}
#endif
			await m_LobbyGate.WaitAsync();
#if DEBUG
			m_bGateHeldInThisFlow.Value = true;
#endif
			try
			{
				await action();
			}
			finally
			{
#if DEBUG
				m_bGateHeldInThisFlow.Value = false;
#endif
				m_LobbyGate.Release();
			}
		}

		public async Task<T> RunExclusiveAsync<T>(Func<Task<T>> action)
		{
#if DEBUG
			if (m_bGateHeldInThisFlow.Value)
			{
				throw new InvalidOperationException(
					$"Lobby {LobbyID}: RunExclusiveAsync was re-entered on the same lobby within the same async flow. " +
					"This gate is not reentrant and a nested call would deadlock (or race, if not awaited) in Release.");
			}
#endif
			await m_LobbyGate.WaitAsync();
#if DEBUG
			m_bGateHeldInThisFlow.Value = true;
#endif
			try
			{
				return await action();
			}
			finally
			{
#if DEBUG
				m_bGateHeldInThisFlow.Value = false;
#endif
				m_LobbyGate.Release();
			}
		}

		[JsonIgnore]
		public bool? LastFullMeshConnectivityCheckOutcome { get; private set; } = null;

		[JsonIgnore]
		public int FullMeshCheckAttempt { get; private set; } = 0;

		[JsonIgnore]
		public Int64 FullMeshCheckID { get; private set; } = 0;

		[JsonIgnore]
		private Int64 m_TimeToRetryFullMeshChecks = -1;

		[JsonIgnore]
		private Int64 m_TimeNextFullMeshSnapshotRequest = -1;

		[JsonIgnore]
		private Dictionary<Int64, HashSet<Int64>> m_FullMeshConnecting = new();

		[JsonIgnore]
		private bool m_bCurrentAttemptHasLegacyResponse = false;

		private static Int64 s_NextFullMeshCheckID = 0;

		[JsonIgnore]
		public ConcurrentDictionary<Int64, ConcurrentList<Int64>> FullMeshConnectivityChecks { get; set; } = new();


		// AC Probes
		[JsonIgnore]
		ConcurrentDictionary<Int64, int> m_dictProbe1_Sent = new();

		[JsonIgnore]
		ConcurrentDictionary<Int64, int> m_dictProbe2_Sent = new();

		[JsonIgnore]
		ConcurrentDictionary<Int64, int> m_dictProbe1_Received = new();

		[JsonIgnore]
		ConcurrentDictionary<Int64, int> m_dictProbe2_Received = new();
		public void RegisterProbeSent_Type1(Int64 userID)
		{
			// AddOrUpdate is atomic; the previous check-then-write on the dictionary indexer
			// could lose an increment when two probes for the same user race.
			m_dictProbe1_Sent.AddOrUpdate(userID, 1, (_, count) => count + 1);
		}

		public void RegisterProbeSent_Type2(Int64 userID)
		{
			m_dictProbe2_Sent.AddOrUpdate(userID, 1, (_, count) => count + 1);
		}

		public void RegisterProbeResponse_Type1(Int64 userID)
		{
			m_dictProbe1_Received.AddOrUpdate(userID, 1, (_, count) => count + 1);
		}

		public async Task RegisterProbeResponse_Malformed_Type1(Int64 userID)
		{
			// register immediately
			using var scope = ServiceLocator.Services.CreateScope();
			var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
			await using var db = await factory.CreateDbContextAsync();
			await Database.AntiCheat.FlagAccountForReview_SuspectProbes(db, userID, MatchID, "Malformed probe response (Type 1)");
		}

		public void RegisterProbeResponse_Type2(Int64 userID)
		{
			m_dictProbe2_Received.AddOrUpdate(userID, 1, (_, count) => count + 1);
		}

		public bool CompleteProbe(Int64 userID, string probeID)
		{
			RegisterProbeResponse_Type1(userID);
			return true;
		}

		public bool CompleteModuleScan(Int64 userID, string scanID)
		{
			RegisterProbeResponse_Type2(userID);
			return true;
		}

		public async Task RegisterProbeResponse_Malformed_Type2(Int64 userID)
		{
			// register immediately
			using var scope = ServiceLocator.Services.CreateScope();
			var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
			await using var db = await factory.CreateDbContextAsync();
			await Database.AntiCheat.FlagAccountForReview_SuspectProbes(db, userID, MatchID, "Malformed probe response (Type 2)");
		}

		// End AC Probes
		public async Task StartFullMeshConnectivityCheck()
		{
			await RunExclusiveAsync(() =>
			{
				FullMeshCheckID = Interlocked.Increment(ref s_NextFullMeshCheckID);
				FullMeshCheckAttempt = 1;
				m_TimeToRetryFullMeshChecks = -1;
				LastFullMeshConnectivityCheckOutcome = null;
				BeginFullMeshConnectivityCheckAttempt();
				return Task.CompletedTask;
			});
		}

		// End AC Probes
		private sealed record MeshParticipant(LobbyMember Member, UserSession Session, RealtimeConnection? Socket);
		private Dictionary<long, MeshParticipant> m_MeshParticipants = new();

		private void BeginMeshCheckLocked()
		{
			FullMeshCheckAttempt = 1;
			m_MeshParticipants = new();
			m_TimeToRetryFullMeshChecks = -1;
			LastFullMeshConnectivityCheckOutcome = null;
			BeginFullMeshConnectivityCheckAttempt();
		}

		private enum EStartPhase { None, MeshCheck, }

		private volatile EStartPhase m_StartPhase = EStartPhase.None;

		internal enum EStartResult { Begun, AlreadyStarted, NotReady, NotHost, NotMember }

		internal Task<(EStartResult Result, IReadOnlyList<Int64> Missing)> BeginStartAsync(Int64 requesterID) => RunExclusiveAsync(() =>
		{
			IReadOnlyList<Int64> none = Array.Empty<Int64>();
			if (GetMemberFromUserID(requesterID) == null) return Task.FromResult((EStartResult.NotMember, none));
			if (Owner != requesterID) return Task.FromResult((EStartResult.NotHost, none));
			if (State != ELobbyState.GAME_SETUP) return Task.FromResult((EStartResult.AlreadyStarted, none));
			IReadOnlyList<Int64> notReady = Members.Where(member => member.IsHuman() && member.UserID != Owner && !member.IsReady).Select(member => member.UserID).ToArray();
			if (notReady.Count > 0) return Task.FromResult((EStartResult.NotReady, notReady));

			State = ELobbyState.COUNTDOWN;
			m_StartPhase = EStartPhase.MeshCheck;
			DirtyRetransmitLobbyList();
			s_log.LogInformation("Lobby {LobbyId}: start requested, running the mesh check", LobbyID);
			BeginMeshCheckLocked();
			if (EnsureMeshCheckIsCurrentLocked()) SendFullMeshConnectivityCheckRequestToMembers();
			return Task.FromResult((EStartResult.Begun, none));
		});

		internal void CancelStartForSettingsChangeLocked()
		{
		}

		public async Task BroadcastStartGameAsync()
		{
			Dictionary<Int64, string?> screenshotURLs = new();
			foreach (LobbyMember lobbyMember in Members)
			{
				if (lobbyMember.IsHuman())
				{
					string? screenshotURL = await S3CredentialManager.GetPresignedURL(EMetadataFileType.FILE_TYPE_SCREENSHOT, EScreenshotType.SCREENSHOT_TYPE_LOADSCREEN, MatchID, lobbyMember.UserID, lobbyMember.SlotIndex, TimeCreated);
					screenshotURLs[lobbyMember.UserID] = String.IsNullOrEmpty(screenshotURL) ? null : screenshotURL;
				}
			}
			foreach (LobbyMember lobbyMember in Members)
			{
				if (lobbyMember.GetSession().TryGetTarget(out UserSession? sess) && sess != null)
				{
					RealtimeOut.Fire(RealtimeOut.Session(sess).GameStart(new GameStartEvent
					{
						LobbyId = LobbyID,
						MatchId = (long)MatchID,
						RngSeed = RNGSeed,
						ScreenshotUrl = screenshotURLs.GetValueOrDefault(lobbyMember.UserID)
					}));
				}
			}
			DirtyRetransmit();
		}

		private bool EnsureMeshCheckIsCurrentLocked()
		{
			if (FullMeshCheckID == 0) return false;
			return false;
		}

		public Task<bool?> GetValidatedMeshCheckResultAsync(long checkID) => RunExclusiveAsync(() =>
		{
			EnsureMeshCheckIsCurrentLocked();
			return Task.FromResult(checkID == FullMeshCheckID && checkID != 0
				? LastFullMeshConnectivityCheckOutcome : (bool?)false);
		});

		private void CompleteMeshCheck(bool success, string? reason, List<MeshPair> missing)
		{
			if (!PendingFullMeshConnectivityChecks) return;
			PendingFullMeshConnectivityChecks = false;
			TimeStartFullMeshChecks = -1;
			m_TimeToRetryFullMeshChecks = -1;
			LastFullMeshConnectivityCheckOutcome = success;
		}

		private void BeginFullMeshConnectivityCheckAttempt()
		{
			PendingFullMeshConnectivityChecks = true;
			FullMeshConnectivityChecks = new();
			m_FullMeshConnecting = new();
			TimeStartFullMeshChecks = Environment.TickCount64;
			m_TimeNextFullMeshSnapshotRequest = TimeStartFullMeshChecks + FullMeshCheckSettings.SnapshotIntervalMs;
		}

		private bool IsFullMeshPairStillConnecting(Int64 userA, Int64 userB)
		{
			return (m_FullMeshConnecting.TryGetValue(userA, out HashSet<Int64>? fromA) && fromA.Contains(userB))
				|| (m_FullMeshConnecting.TryGetValue(userB, out HashSet<Int64>? fromB) && fromB.Contains(userA));
		}

		// one line per judged attempt, so the window can be tuned from real connect times
		private void LogFullMeshCheckAttempt(bool bMeshComplete, List<MissingConnectionEntry> lstMissingConnections)
		{
			Int64 elapsedMS = Environment.TickCount64 - TimeStartFullMeshChecks;
			string strMissing = string.Join(", ", lstMissingConnections
				.Select(c => (Math.Min(c.source_user_id, c.target_user_id), Math.Max(c.source_user_id, c.target_user_id)))
				.Distinct()
				.Select(p => $"{p.Item1}<->{p.Item2}"));
			string strConnecting = string.Join(", ", lstMissingConnections
				.Where(c => IsFullMeshPairStillConnecting(c.source_user_id, c.target_user_id))
				.Select(c => (Math.Min(c.source_user_id, c.target_user_id), Math.Max(c.source_user_id, c.target_user_id)))
				.Distinct()
				.Select(p => $"{p.Item1}<->{p.Item2}"));

			Console.WriteLine("[Lobby {0}] Mesh check {1} attempt {2}/{3}: {4} after {5} ms with {6} humans{7}",
				LobbyID, FullMeshCheckID, FullMeshCheckAttempt, FullMeshCheckSettings.MaxAttempts,
				bMeshComplete ? "complete" : "incomplete", elapsedMS, GetNumberOfHumans(),
				bMeshComplete ? "" : $", missing {strMissing}{(strConnecting.Length > 0 ? $" (still connecting {strConnecting})" : "")}");
		}

		private void LogFullMeshCheckAttempt(bool bMeshComplete, List<MeshPair> lstMissingConnections)
		{
			Int64 elapsedMS = Environment.TickCount64 - TimeStartFullMeshChecks;
			string strMissing = string.Join(", ", lstMissingConnections
				.Select(c => (Math.Min(c.SourceUserId, c.TargetUserId), Math.Max(c.SourceUserId, c.TargetUserId)))
				.Distinct()
				.Select(p => $"{p.Item1}<->{p.Item2}"));
			string strConnecting = string.Join(", ", lstMissingConnections
				.Where(c => IsFullMeshPairStillConnecting(c.SourceUserId, c.TargetUserId))
				.Select(c => (Math.Min(c.SourceUserId, c.TargetUserId), Math.Max(c.SourceUserId, c.TargetUserId)))
				.Distinct()
				.Select(p => $"{p.Item1}<->{p.Item2}"));

			s_log.LogInformation("Lobby {LobbyId}: mesh check {MeshCheckId} attempt {Attempt}/{MaxAttempts} {MeshResult} after {ElapsedMs} ms with {HumanCount} humans{MeshDetail}",
				LobbyID, FullMeshCheckID, FullMeshCheckAttempt, FullMeshCheckSettings.MaxAttempts,
				bMeshComplete ? "complete" : "incomplete", elapsedMS, GetNumberOfHumans(),
				bMeshComplete ? "" : $", missing {strMissing}{(strConnecting.Length > 0 ? $" (still connecting {strConnecting})" : "")}");
		}

		private void SendFullMeshConnectivityCheckRequestToMembers()
		{
			RealtimeOut.Fire(RealtimeOut.Lobby(LobbyID).MeshCheckRequest(new MeshCheckRequestEvent { MeshCheckId = FullMeshCheckID, Attempt = FullMeshCheckAttempt }));
		}

		// Re-issues signalling between the pairs that failed to connect. This is the same handshake a player
		// gets when they join, which is why manually rejoining the lobby often repairs a broken mesh.
		private void RestartSignallingForMissingConnections(List<MissingConnectionEntry> lstMissingConnections)
		{
			HashSet<(Int64, Int64)> alreadyResignalled = new();

			foreach (MissingConnectionEntry missingConnection in lstMissingConnections)
			{
				Int64 lowUserID = Math.Min(missingConnection.source_user_id, missingConnection.target_user_id);
				Int64 highUserID = Math.Max(missingConnection.source_user_id, missingConnection.target_user_id);

				if (!alreadyResignalled.Add((lowUserID, highUserID)))
				{
					continue;
				}

				LobbyMember? sourceMember = GetMemberFromUserID(missingConnection.source_user_id);
				LobbyMember? targetMember = GetMemberFromUserID(missingConnection.target_user_id);

				if (sourceMember == null || targetMember == null)
				{
					continue;
				}

				Console.WriteLine("[Lobby {0}] Re-signalling {1} <-> {2} before mesh check retry", LobbyID, sourceMember.UserID, targetMember.UserID);

				SendStartSignallingToMember(sourceMember, targetMember);
				SendStartSignallingToMember(targetMember, sourceMember);
			}
		}

		private void SendStartSignallingToMember(LobbyMember recipient, LobbyMember peer)
		{
			if (recipient.GetSession().TryGetTarget(out UserSession? recipientSession) && recipientSession != null)
			{
				WebSocketMessage_NetworkStartSignalling signallingMsg = new WebSocketMessage_NetworkStartSignalling();
				signallingMsg.msg_id = (int)EWebSocketMessageID.NETWORK_CONNECTION_START_SIGNALLING;
				signallingMsg.lobby_id = LobbyID;
				signallingMsg.user_id = peer.UserID;
				signallingMsg.preferred_port = peer.Port;
				signallingMsg.middleware_id = peer.MiddlewareUserID;
				recipientSession.QueueWebsocketSend(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(signallingMsg)));
			}
		}

		public async Task StoreFullMeshConnectivityResponse(Int64 sourceUser, WebSocketMessage_FullMeshConnectivityCheckResponseFromUser response)
		{
			await RunExclusiveAsync(() =>
			{
				bool bLegacyResponse = FullMeshCheckProtocol.IsLegacyResponse(response);
				bool bMatchesCurrentAttempt = FullMeshCheckProtocol.MatchesCurrentAttempt(
					response,
					FullMeshCheckID,
					FullMeshCheckAttempt);

				LobbyMember? sourceMember = GetMemberFromUserID(sourceUser);
				if (PendingFullMeshConnectivityChecks
					&& m_TimeToRetryFullMeshChecks == -1
					&& sourceMember?.IsHuman() == true
					&& bMatchesCurrentAttempt)
				{
					m_bCurrentAttemptHasLegacyResponse |= bLegacyResponse;
					FullMeshConnectivityChecks[sourceUser] = new ConcurrentList<Int64>(response.connectivity_map);
					m_FullMeshConnecting[sourceUser] = new HashSet<Int64>(response.connecting_map);
				}

				ProcessPendingFullMeshConnectivityChecksInternal();
				return Task.CompletedTask;
			});
		}

		// Re-issues signalling between the pairs that failed to connect. This is the same handshake a player
		// gets when they join, which is why manually rejoining the lobby often repairs a broken mesh.
		private void RestartSignallingForMissingConnections(List<MeshPair> lstMissingConnections)
		{
			HashSet<(Int64, Int64)> alreadyResignalled = new();

			foreach (MeshPair missingConnection in lstMissingConnections)
			{
				Int64 lowUserID = Math.Min(missingConnection.SourceUserId, missingConnection.TargetUserId);
				Int64 highUserID = Math.Max(missingConnection.SourceUserId, missingConnection.TargetUserId);

				if (!alreadyResignalled.Add((lowUserID, highUserID)))
				{
					continue;
				}

				LobbyMember? sourceMember = GetMemberFromUserID(missingConnection.SourceUserId);
				LobbyMember? targetMember = GetMemberFromUserID(missingConnection.TargetUserId);

				if (sourceMember == null || targetMember == null)
				{
					continue;
				}

				s_log.LogDebug("Lobby {LobbyId}: re-signalling {SourceUserId} <-> {TargetUserId} before mesh check retry", LobbyID, sourceMember.UserID, targetMember.UserID);

				RestartPairLocked(sourceMember, targetMember, true);
			}
		}

		private readonly PeerPairs m_PeerPairs = new();

		private static IReadOnlyList<string>? TransportsOf(LobbyMember member) =>
			member.GetSession().TryGetTarget(out UserSession? session) ? session?.PeerTransports : null;

		// Step 2 needs both account ids at the provider, so only the registered linked-account providers count as plugin transports;
		// read lazily, so a pair where a member listed no transports never resolves them
		private static IEnumerable<string> LinkedAccountProviderNames()
		{
			foreach (GenOnlineService.Rest.ILinkedAccountProvider provider in ServiceLocator.Services.GetServices<GenOnlineService.Rest.ILinkedAccountProvider>())
			{
				yield return provider.Name;
			}
		}

		private void RestartPairLocked(LobbyMember a, LobbyMember b, bool advance)
		{
			IReadOnlyList<string>? transportsA = TransportsOf(a);
			IReadOnlyList<string>? transportsB = TransportsOf(b);
			m_PeerPairs.Restart(a.UserID, b.UserID, advance, ConnectionOrder.SharedTransport(transportsA, transportsB, LinkedAccountProviderNames()) != null, NowMs);
			MarkLiveDirty();
		}

		private long NowMs => Clock.GetUtcNow().ToUnixTimeMilliseconds();

		internal Task ReportPeerTransportAsync(Int64 sourceUserID, Int64 targetUserID, string transport) => RunExclusiveAsync(() =>
		{
			if (sourceUserID != targetUserID && GetMemberFromUserID(sourceUserID) != null && GetMemberFromUserID(targetUserID) != null)
			{
				m_PeerPairs.SetWinner(sourceUserID, targetUserID, transport);
				// a winner report follows a RequestSignalling that forgot the pair, so it records the caller's link again
				m_ReportedConnections[(sourceUserID, targetUserID)] = 0;
				MarkLiveDirty();
			}
			return Task.CompletedTask;
		});

		private bool IsPairConnected(Int64 userA, Int64 userB) =>
			m_ReportedConnections.ContainsKey((userA, userB)) && m_ReportedConnections.ContainsKey((userB, userA));

		internal void ForgetConnection(Int64 userA, Int64 userB)
		{
			m_ReportedConnections.TryRemove((userA, userB), out _);
			m_ReportedConnections.TryRemove((userB, userA), out _);
			MarkLiveDirty();
		}

		// a match keeps its peer links across a hub reconnect, so its unconnected pairs restart like those of a lobby
		internal static bool ResignalsAfterReconnect(ELobbyState state) =>
			state == ELobbyState.GAME_SETUP || state == ELobbyState.COUNTDOWN || state == ELobbyState.INGAME;

		internal Task ResendSignallingAfterReconnectAsync(Int64 userID) => RunExclusiveAsync(() =>
		{
			LobbyMember? member = GetMemberFromUserID(userID);
			bool returning = member != null && IsReturningFromHandoverLocked(member);
			m_HandoverReturning.Remove(userID);
			if (member == null || !ResignalsAfterReconnect(State))
			{
				EndHandoverSignallingIfDoneLocked();
				return Task.CompletedTask;
			}

			foreach (LobbyMember peer in Members)
			{
				if (peer == member || !peer.IsHuman() || !peer.GetSession().TryGetTarget(out UserSession? peerSession) || peerSession == null
					|| IsPairConnected(userID, peer.UserID))
				{
					continue;
				}

				(Int64, Int64) pair = PairKey(userID, peer.UserID);
				bool peerReturning = IsReturningFromHandoverLocked(peer);
				// only a member still on the connection it came back on skips a pair the handover already restarted,
				// any newer connection restarts its pairs as an ordinary reconnect does
				if (returning && m_HandoverRestartedPairs.Contains(pair))
				{
					continue;
				}

				if (returning && peerReturning)
				{
					DeferHandoverPairLocked(pair);
					continue;
				}

				CancelDeferredHandoverPairLocked(pair);
				s_log.LogDebug("Lobby {LobbyId}: re-signalling {SourceUserId} <-> {TargetUserId} after a reconnect", LobbyID, userID, peer.UserID);
				RestartPairLocked(member, peer, false);

				// an ordinary reconnect's restart is not the handover's one, so the other member's return restarts the pair again
				if (returning)
				{
					m_HandoverRestartedPairs.Add(pair);
				}
				else
				{
					m_HandoverRestartedPairs.Remove(pair);
				}
			}

			EndHandoverSignallingIfDoneLocked();
			return Task.CompletedTask;
		});

		private readonly Dictionary<Int64, object?> m_HandoverReturning = new();

		private readonly HashSet<(Int64, Int64)> m_HandoverRestartedPairs = new();

		private static (Int64, Int64) PairKey(Int64 userA, Int64 userB) => (Math.Min(userA, userB), Math.Max(userA, userB));

		private bool IsReturningFromHandoverLocked(LobbyMember member) =>
			m_HandoverReturning.TryGetValue(member.UserID, out object? connection)
			&& member.GetSession().TryGetTarget(out UserSession? session) && session != null && !session.IsRetired
			&& ReferenceEquals(session.PeerTransportsConnection, connection);

		private void DeferHandoverPairLocked((Int64, Int64) pair)
		{

			s_log.LogDebug("Lobby {LobbyId}: re-signalling {SourceUserId} <-> {TargetUserId} waits for the other member back from the handover", LobbyID, pair.Item1, pair.Item2);
		}

		private bool CancelDeferredHandoverPairLocked((Int64, Int64) pair)
		{
			return true;
		}

		private void EndHandoverSignallingIfDoneLocked()
		{
			foreach (Int64 userID in m_HandoverReturning.Keys.ToArray())
			{
				LobbyMember? member = GetMemberFromUserID(userID);
				if (member == null || !IsReturningFromHandoverLocked(member))
				{
					m_HandoverReturning.Remove(userID);
				}
			}
		}

		public async Task ProcessPendingFullMeshConnectivityChecks()
		{
			// Lock-free early-out: a check that starts right after is picked up on the next tick, the gate re-checks authoritatively
			if (!PendingFullMeshConnectivityChecks)
			{
				return;
			}

			await RunExclusiveAsync(() =>
			{
				ProcessPendingFullMeshConnectivityChecksInternal();
				return Task.CompletedTask;
			});
		}

		// Must only be called while holding m_LobbyGate (via RunExclusiveAsync).
		private void ProcessPendingFullMeshConnectivityChecksInternal()
		{
			if (!EnsureMeshCheckIsCurrentLocked() || !PendingFullMeshConnectivityChecks) return;
			if (m_TimeToRetryFullMeshChecks != -1)
			{
				if (Environment.TickCount64 < m_TimeToRetryFullMeshChecks) return;
				m_TimeToRetryFullMeshChecks = -1;
				BeginFullMeshConnectivityCheckAttempt();
				SendFullMeshConnectivityCheckRequestToMembers();
				return;
			}

			var missing = new List<MeshPair>();
			foreach (var source in m_MeshParticipants.Keys)
				foreach (var target in m_MeshParticipants.Keys)
					if (source != target && (!FullMeshConnectivityChecks.TryGetValue(source, out var connected) || !connected.Contains(target)))
						missing.Add(new() { SourceUserId = source, TargetUserId = target });
			bool disabled = IsFullMeshCheckDisabled();
			bool allReported = m_MeshParticipants.Keys.All(FullMeshConnectivityChecks.ContainsKey);
			bool complete = disabled || (allReported && missing.Count == 0);
			bool attemptTimedOut = Environment.TickCount64 - TimeStartFullMeshChecks >= FullMeshCheckSettings.AttemptWindowMs;
			if (!complete && !attemptTimedOut)
			{
				if (Environment.TickCount64 >= m_TimeNextFullMeshSnapshotRequest)
				{
					m_TimeNextFullMeshSnapshotRequest = Environment.TickCount64 + FullMeshCheckSettings.SnapshotIntervalMs;
					SendFullMeshConnectivityCheckRequestToMembers();
				}
				return;
			}
			LogFullMeshCheckAttempt(complete, missing);
			if (FullMeshCheckProtocol.ShouldRetry(complete, FullMeshCheckAttempt, FullMeshCheckSettings.MaxAttempts))
			{
				++FullMeshCheckAttempt;
				RestartSignallingForMissingConnections(missing.Where(connection => !IsFullMeshPairStillConnecting(connection.SourceUserId, connection.TargetUserId)).ToList());
				m_TimeToRetryFullMeshChecks = Environment.TickCount64 + FullMeshCheckSettings.RetryDelayMs;
				return;
			}
			CompleteMeshCheck(complete, complete ? null : allReported ? "missing_connections" : "timeout", disabled ? new() : missing);
		}

		private static bool IsFullMeshCheckDisabled() =>
			Program.g_Config?.GetSection("Core").GetValue<bool>("disable_full_mesh_check") == true;

		public void AddPassword(string password)
		{
			if (IsPassworded && Password == password)
			{
				return;
			}

			Password = password;
			IsPassworded = true;
			DirtyRetransmitLobbyList();
		}

		public void RemovePassword()
		{
			if (!IsPassworded && Password.Length == 0)
			{
				return;
			}

			Password = String.Empty;
			IsPassworded = false;
			DirtyRetransmitLobbyList();
		}

		public double GetLatitude() { return m_dHostLatitude; }
		public double GetLongitude() { return m_dHostLongitude; }

		public Task SetMatchID(UInt64 a_matchID)
		{
			MatchID = a_matchID;

			// Reported outcomes are per-match, not per-lobby. Nothing guards a lobby from entering INGAME
			// more than once, so drop anything carried over from a previous match on this lobby.
			ReportedOutcomes.Clear();

			// store on each player
			foreach (LobbyMember member in Members)
			{
				if (member.GetSession().TryGetTarget(out UserSession? session))
				{
					session.RegisterHistoricMatchID(MatchID, member.SlotIndex, member.Side, TimeCreated);
				}
			}

			DirtyRetransmit();
			return Task.CompletedTask;
		}

		// NOTE: Do not use Members.Length on a lobby. It will include empty slots. Use NumCurrentPlayers instead
		public int NumCurrentPlayers
		{
			get
			{
				// TODO: More optimal to store this instead of looping for it every time
				int currentPlayers = 0;
				foreach (LobbyMember member in Members)
				{
					if (member.SlotState != EPlayerType.SLOT_CLOSED && member.SlotState != EPlayerType.SLOT_OPEN)
					{
						++currentPlayers;
					}
				}

				return currentPlayers;
			}
		}
		//public int MaxPlayers { get; private set; } = 0;
		public int MaxPlayers
		{
			get
			{
				// TODO: More optimal to store this instead of looping for it every time
				int maxPlayers = 0;
				foreach (LobbyMember member in Members)
				{
					if (member.SlotState != EPlayerType.SLOT_CLOSED)
					{
						++maxPlayers;
					}
				}

				return maxPlayers;
			}
		}

		public bool IsVanillaTeamsOnly { get; private set; } = false;
		public UInt32 StartingCash { get; private set; } = 0;
		public bool IsLimitSuperweapons { get; private set; } = false;
		public bool IsTrackingStats { get; private set; } = false;
		public bool IsPassworded { get; private set; } = false;

		[JsonIgnore] // never serialize the password, we only need it on the service
		public string Password { get; private set; } = String.Empty;

		public bool AllowObservers { get; private set; } = false;

		// false for a quick match lobby whose playlist has allow_army_selection off: every side stays random
		public bool AllowArmySelection { get; private set; } = true;

		// A quick match of one human against a bot runner, which never rates and where the bot always plays the GLA Stealth General
		public bool IsBotOpponent { get; private set; } = false;

		internal const int BotSide = 13;

		internal bool IsBotRunner(Int64 userID) => IsBotOpponent && StaffRoles.HasPermission(userID, Permissions.BotsRun);

		internal void SetQuickMatchPlaylist(int playlistID, bool allowArmySelection, bool botOpponent)
		{
			AllowArmySelection = allowArmySelection;
			IsBotOpponent = botOpponent;
			MarkLiveDirty();
		}

		// player and request pairs already kept for staff review in this lobby, so a repeat costs no database write
		private readonly ConcurrentDictionary<(Int64 UserID, string Request), byte> m_IllegalRequestReports = new();

		internal bool TryMarkIllegalRequestReported(Int64 userID, string request) => m_IllegalRequestReports.TryAdd((userID, request), 0);

		public UInt32 ExeCRC { get; private set; } = 0;
		public UInt32 IniCRC { get; private set; } = 0;

		[JsonIgnore]
		public string Game { get; private set; } = String.Empty;

		public Int16 NetworkRoomID { get; private set; } = -1;

		public int RNGSeed { get; private set; } = -1;

		private readonly ConcurrentDictionary<(Int64 Reporter, Int64 Peer), byte> m_ReportedConnections = new();

		public ELobbyType LobbyType { get; private set; } = ELobbyType.CustomGame;

		// quick match lobbies only admit the players the matchmaker paired
		public HashSet<Int64> MatchedUserIDs { get; } = new();

		internal Dictionary<Int64, LobbyInviteEntry> Invites { get; } = new();
		internal const int InviteLifetimeMinutes = 10;
		internal const int InviteResendSeconds = 15;

		internal Task<string?> InviteAsync(Int64 actor, Int64 target) => RunExclusiveAsync(() =>
		{
			if (GetMemberFromUserID(actor) == null) return Task.FromResult<string?>(ErrorCodes.LobbyNotMember);
			if (State != ELobbyState.GAME_SETUP || LobbyType != ELobbyType.CustomGame) return Task.FromResult<string?>(ErrorCodes.LobbyNotInSetup);
			if (GetMemberFromUserID(target) != null) return Task.FromResult<string?>(ErrorCodes.LobbyAlreadyMember);

			DateTime now = DateTime.UtcNow;
			foreach (var expired in Invites.Where(pair => pair.Value.Expires <= now).Select(pair => pair.Key).ToArray()) Invites.Remove(expired);
			if (Invites.TryGetValue(target, out var pending) && pending.Expires > now.AddMinutes(InviteLifetimeMinutes).AddSeconds(-InviteResendSeconds))
				return Task.FromResult<string?>(ErrorCodes.LobbyInvitePending);
			Invites[target] = new LobbyInviteEntry(Guid.NewGuid().ToString("N"), now.AddMinutes(InviteLifetimeMinutes));
			return Task.FromResult<string?>(null);
		});

		public string Region { get; private set; } = "";
		public int EstimatedLatency { get; private set; } = 999999;

		public UInt16 MaximumCameraHeight { get; private set; } = GenOnlineService.Constants.g_DefaultCameraMaxHeight;

        [JsonIgnore] // This is not serialized as the client doesn't need to know, the service checks it
        public ELobbyJoinability LobbyJoinability { get; private set; } = ELobbyJoinability.Public; // public by default


        public const int maxLobbySize = 8;


        public const int DefaultSlotCount = 8;
		public const int ExtendedSlotCount = 12;
		public const string TwelveSlotsFlag = "client.lobby.twelve_slots";

		// The slot ranges the game itself accepts (GameInfo.cpp ParseAsciiStringToGameInfo), the client indexes arrays with these
		public const int MultiplayerColorCount = 8; // Zero Hour multiplayer.ini
		public static bool IsValidColor(int color) => color >= -1 && color < MultiplayerColorCount;
		// random never conflicts, a real colour belongs to one occupied slot at a time
		public static bool IsColorTaken(int color, IEnumerable<int> otherColors) => color >= 0 && otherColors.Contains(color);
		public static bool IsValidStartPosition(int startPosition, int slotCount = DefaultSlotCount) => startPosition >= -1 && startPosition < slotCount;
		public static bool IsValidTeam(int team, int slotCount = DefaultSlotCount) => team >= -1 && team < slotCount / 2;
		// random, the observer seat or one of the twelve playable factions (the Boss General is not offered)
		public static bool IsValidSide(int side) => side == -1 || side == ClientFeatures.ObserverSide
			|| (side >= Database.FactionStats.FirstSide && side < Database.FactionStats.FirstSide + FactionStatsStructure.numSides);

		public LobbyMember[] Members { get; private set; } = new LobbyMember[DefaultSlotCount];

		// a lobby has 8 slots unless it was created with the twelve slot flag, the wire list is as long as the slot count
		[JsonIgnore]
		public int SlotCount => Members.Length;

		public EKnownAnticheatID AnticheatID { get; private set; } = EKnownAnticheatID.GO_INTEGRATED_AC;

		[JsonIgnore]
		public ConcurrentDictionary<Int64, DateTime> TimeMemberLeft { get; private set; } = new();

		// every player who joined this lobby, kept for the lobby's lifetime so connection reports may name a former member
		private readonly ConcurrentDictionary<Int64, byte> m_EverMemberUserIDs = new();

		public bool WasEverMember(Int64 userID) => m_EverMemberUserIDs.ContainsKey(userID);

		// Records the first time each player's in-game WebSocket connection dropped (i.e., when they first "quit"
		// while the match was in progress). Only the first disconnect is stored � reconnects do not reset it.
		// Used by DetermineLobbyWinnerIfNotPresent to find who abandoned first (= loser) vs last (= winner).
		// NOTE: These are mutated from HTTP/websocket threads and the lobby tick loop at the same time, so they must
		// be concurrent collections.
		[JsonIgnore]
		public ConcurrentDictionary<Int64, DateTime> TimePlayerAbandonedIngame { get; private set; } = new();

		// Records which players submitted their own /Outcome for this match, and what they claimed.
		// Kept here rather than on UserSession because a disconnected player's session is destroyed before
		// the lobby closes - and that player is exactly the one the winner determination needs to reason
		// about. Used by DetermineLobbyWinnerIfNotPresent to tell "reported a loss" apart from "never
		// reported", which the stored won flag alone cannot express (it defaults to false).
		[JsonIgnore]
		public ConcurrentDictionary<Int64, bool> ReportedOutcomes { get; private set; } = new();

		/// <summary>
		/// Records the moment a player's WebSocket dropped while the lobby was in INGAME state.
		/// Only the FIRST disconnect is stored; subsequent reconnect/disconnect cycles are ignored
		/// so that a player who briefly loses connection is not penalised more than the player who
		/// intentionally killed the game first.
		/// </summary>
		public void RecordPlayerIngameAbandon(Int64 userId)
		{
			DateTime abandonTime = DateTime.UtcNow;
			if (TimePlayerAbandonedIngame.TryAdd(userId, abandonTime))
			{
				Console.WriteLine("[Lobby {0}] Recorded in-game abandon for user {1} at {2:O}", LobbyID, userId, abandonTime);
			}
		}

		/// <summary>
		/// Removes the in-game abandon timestamp for a player who successfully reconnected.
		/// This ensures a future disconnect records the correct (later) quit time.
		/// </summary>
		public void ClearPlayerIngameAbandon(Int64 userId)
		{
			if (TimePlayerAbandonedIngame.TryRemove(userId, out _))
			{
				Console.WriteLine("[Lobby {0}] Cleared in-game abandon record for reconnected user {1}", LobbyID, userId);
			}
		}

		/// <summary>
		/// Records that a player reported their own match outcome. Only the FIRST report is kept: the
		/// outcome endpoint can be called repeatedly for the same match, and a later call must not be
		/// able to flip a result that was already reported.
		/// </summary>
		public void RecordPlayerOutcome(Int64 userId, bool bWon)
		{
			if (ReportedOutcomes.TryAdd(userId, bWon))
			{
				Console.WriteLine("[Lobby {0}] Recorded reported outcome for user {1}: won={2}", LobbyID, userId, bWon);
			}
		}

		// Initial sync retries only resend lobby state.
		private int m_lobbyUpdatePending = 0;
		private int m_lobbyListUpdatePending = 0;

		[JsonIgnore]
		private Int64 m_LastInitialSync = Environment.TickCount64;

		[JsonIgnore]
		private int m_InitialSyncs = 0;

		[JsonIgnore]
		private Int64 m_NextProbe = 0;

		// used for ping calculation but never sent to clients
		[JsonIgnore]
		private double m_dHostLatitude = 0;

		[JsonIgnore]
		private double m_dHostLongitude = 0;

		public Lobby(Int64 lobby_id, UserSession owner, string name, ELobbyState state, string map_name, string map_path, bool vanilla_teams, UInt32 starting_cash, bool limit_superweapons,
			bool track_stats, bool passworded, string password, bool map_official, int rng_seed, Int16 network_room, bool allow_observers, UInt16 max_cam_height, UInt32 exe_crc, UInt32 ini_crc,
			int max_players, ELobbyType lobbyType, EKnownAnticheatID inAnticheatID)
		{
			LobbyID = lobby_id;
			Owner = owner.m_UserID;

			string strAnticheatName = "OTHER AC";
			if (inAnticheatID == EKnownAnticheatID.NONE)
			{
				strAnticheatName = "\u26C9";
			}
			else if (inAnticheatID == EKnownAnticheatID.GO_INTEGRATED_AC)
			{
				strAnticheatName = "\u26CA";
			}
			else if (inAnticheatID == EKnownAnticheatID.EASY_ANTICHEAT)
			{
				strAnticheatName = "\u26CA";
			}


			Name = String.Format("[{0}][{1}] {2}", owner.m_strContinent, strAnticheatName, name);
			Region = String.Format("{0}", owner.GetFullContinentName());
			m_dHostLatitude = owner.m_dLatitude;
			m_dHostLongitude = owner.m_dLongitude;
			State = state;
			MapName = map_name;
			MapPath = FixMapPathForGame(map_path);
			IsMapOfficial = map_official;
			IsVanillaTeamsOnly = vanilla_teams;
			StartingCash = starting_cash;
			IsLimitSuperweapons = limit_superweapons;
			IsTrackingStats = track_stats;
			IsPassworded = passworded;
			Password = password;
			AllowObservers = allow_observers;
			ExeCRC = exe_crc;
			IniCRC = ini_crc;
			NetworkRoomID = network_room;
			RNGSeed = rng_seed;
			MaximumCameraHeight = max_cam_height;
			LobbyType = lobbyType;
			Members = new LobbyMember[maxLobbySize];
			AnticheatID = inAnticheatID;

			// create default slots
			for (UInt16 i = 0; i < maxLobbySize; ++i)
			{
				LobbyMember placeholderMember = new LobbyMember(this, null, -1, String.Empty, String.Empty, 0, -1, -1, -1, i < max_players ? EPlayerType.SLOT_OPEN : EPlayerType.SLOT_CLOSED, i, true);
				Members[i] = placeholderMember;
			}

        }

        public event Action<Lobby>? OnLobbyNeedsDestroyed;

		// Must only be called while holding m_LobbyGate (from within RemoveMember's callback): it reads
		// and mutates Members/Owner and must observe RemoveMember's slot clear atomically with any
		// concurrent join/leave/migration.
		private void OnAfterPlayerLeftLocked(Int64 leavingUserID)
		{
			// NOTE: By the time this is called, the member is no longer in the members list
			bool bNeedsHostMigrate = Owner == leavingUserID;

			// we need human members, not real members
			int numHumanMembers = GetNumberOfHumans();

			if (numHumanMembers == 0)
			{
				Console.ForegroundColor = ConsoleColor.Cyan;
				Console.WriteLine("DeleteLobby: Source A");
				Console.ForegroundColor = ConsoleColor.Gray;

				OnLobbyNeedsDestroyed?.Invoke(this);
			}
			else
			{
				// Host migration is only meaningful in the lobby setup phase.
				// During an active game the P2P host is determined by the game engine,
				// and migrating the server-side owner causes confusing mid-game lobby
				// state broadcasts to surviving clients.
				if (bNeedsHostMigrate && State != ELobbyState.INGAME)
				{
					DoHostMigration();
				}
			}
		}

public async Task FinalizeACChecks()
		{
			// do AC checks
			foreach (var kvPair in m_dictProbe1_Sent)
			{
				Int64 userID = kvPair.Key;

				if (!m_dictProbe1_Received.ContainsKey(userID))
				{
					m_dictProbe1_Received[userID] = 0;
				}

				if (m_dictProbe1_Received[userID] != kvPair.Value)
				{
					using var scope = ServiceLocator.Services.CreateScope();
					var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
					await using var db = await factory.CreateDbContextAsync();
					await Database.AntiCheat.FlagAccountForReview_SuspectProbes(db, userID, MatchID, String.Format("Missing probe response (Type 1): Sent {0}, Got {1} responses", kvPair.Value, m_dictProbe1_Received[userID]));
				}
			}

			foreach (var kvPair in m_dictProbe2_Sent)
			{
				Int64 userID = kvPair.Key;

				if (!m_dictProbe2_Received.ContainsKey(userID))
				{
					m_dictProbe2_Received[userID] = 0;
				}

				if (m_dictProbe2_Received[userID] != kvPair.Value)
				{
					using var scope = ServiceLocator.Services.CreateScope();
					var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
					await using var db = await factory.CreateDbContextAsync();
					await Database.AntiCheat.FlagAccountForReview_SuspectProbes(db, userID, MatchID, String.Format("Missing probe response (Type 1): Sent {0}, Got {1} responses", kvPair.Value, m_dictProbe2_Received[userID]));
				}
			}
		}

		// Runs under the per-lobby gate: this mutates slot state and previously ran unguarded,
		// racing against AddMember/RemoveMember/other slot updates. Sequential with (never nested
		// inside) StartFullMeshConnectivityCheck's own gate use - callers await this first and then
		// await StartFullMeshConnectivityCheck as a separate gated operation, so the gate is never
		// re-entered.
		public async Task CloseOpenSlots()
		{
			await RunExclusiveAsync(() =>
			{
				foreach (LobbyMember member in Members)
				{
					if (member.SlotState == EPlayerType.SLOT_OPEN)
					{
						member.SetPlayerSlotState(EPlayerType.SLOT_CLOSED);
					}
				}

				DirtyRetransmit();
				return Task.CompletedTask;
			});
		}

		// Must only be called while holding m_LobbyGate (currently only true from
		// OnAfterPlayerLeftLocked, itself only called from within RemoveMember's callback).
		private void DoHostMigration()
		{
			Int64 oldOwner = Owner;

			foreach (LobbyMember member in Members)
			{
				if (member.SlotState == EPlayerType.SLOT_PLAYER)
				{
					if (member.UserID != oldOwner)
					{
						UInt16 oldSlot = member.SlotIndex;

						Owner = member.UserID;

						member.UpdateSlotIndex(0);
						Members[0] = member;
						Members[oldSlot] = new LobbyMember(this, null, -1, String.Empty, String.Empty, 0, -1, -1, -1, EPlayerType.SLOT_OPEN, oldSlot, true);

						member.SetReadyState(true);
						DirtyRetransmitLobbyList();
						break;
					}
				}
			}
		}

		private void CalculateNextProbeTime(bool bIsFirstProbe)
		{
#if DEBUG
			m_NextProbe = Environment.TickCount64 + (bIsFirstProbe ? 5000 : 30000);
#else
			if (bIsFirstProbe) // 30s
			{
				m_NextProbe = Environment.TickCount64 + 30000;
			}
			else // 5 to 10 min
			{
				int nextProbeInterval = Random.Shared.Next(5, 10);
				m_NextProbe = Environment.TickCount64 + nextProbeInterval * 60000;
			}
#endif
		}

		internal void MarkLoaded(Int64 userID)
		{
		}

		public async Task Tick()
		{
			await ProcessPendingFullMeshConnectivityChecks();

			if (m_NextProbe != 0 && Environment.TickCount64 >= m_NextProbe)
			{
				// send probe
				{
					foreach (LobbyMember memberEntry in Members)
					{
						// per user endpoint
						string? strUploadURI = await S3CredentialManager.GetPresignedURL(EMetadataFileType.FILE_TYPE_SCREENSHOT, EScreenshotType.SCREENSHOT_TYPE_GAMEPLAY, MatchID, memberEntry.UserID, memberEntry.SlotIndex, TimeCreated);

						if (strUploadURI != null) // should never be null really
						{
							WebSocketMessage_Probe probe = new WebSocketMessage_Probe();
							probe.msg_id = (int)EWebSocketMessageID.PROBE;
							probe.url = strUploadURI;
							byte[] bytesJSON = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(probe));

							if (memberEntry.GetSession().TryGetTarget(out UserSession? session))
							{
								session.QueueWebsocketSend(bytesJSON);
							}
						}
					}
				}

				// send probe 2
				{
					WebSocketMessage_Simple probe = new WebSocketMessage_Simple();
					probe.msg_id = (int)EWebSocketMessageID.WS_KEEPALIVE;
					byte[] bytesJSON = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(probe));

					foreach (LobbyMember memberEntry in Members)
					{
						if (memberEntry.GetSession().TryGetTarget(out UserSession? session))
						{
							// TODO_AC: We should increment the number of expected screenshots here (individually for each user, since people might've quit), so we can compare later
							session.QueueWebsocketSend(bytesJSON);

							RegisterProbeSent_Type2(memberEntry.UserID);
						}
					}
				}

				// calculate next probe time
				CalculateNextProbeTime(false);
			}

			if (m_InitialSyncs < 5 && Environment.TickCount64 - m_LastInitialSync > 200)
			{
				m_LastInitialSync = Environment.TickCount64;
				Interlocked.Exchange(ref m_lobbyUpdatePending, 1);
				++m_InitialSyncs;
			}

			if (Interlocked.Exchange(ref m_lobbyUpdatePending, 0) != 0)
			{
				WebSocketMessage_CurrentLobbyUpdate lobbyUpdate = new WebSocketMessage_CurrentLobbyUpdate();
				lobbyUpdate.msg_id = (int)EWebSocketMessageID.LOBBY_CURRENT_LOBBY_UPDATE;

				byte[] bytesJSON = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(lobbyUpdate));

				foreach (LobbyMember memberEntry in Members)
				{
					if (memberEntry.GetSession().TryGetTarget(out UserSession? session))
					{
						UserSession? sess = WebSocketManager.GetSessionFromUser(session.m_UserID, session.GetSessionType());
						if (sess != null)
						{
							Console.WriteLine("[DIRTY LOBBY] Sending WS lobby update for lobby {0}", LobbyID);
							sess.QueueWebsocketSend(bytesJSON);
						}
					}
				}
			}

			if (Interlocked.Exchange(ref m_lobbyListUpdatePending, 0) != 0)
			{
				WebSocketManager.QueueLobbyListUpdateForViewers(NetworkRoomID);
			}
		}

		public async Task<bool> AddMember(UserSession playerSession, string strDisplayName, UInt16 userPreferredPort, bool bHasMap, UserLobbyPreferences lobbyPrefs)
		{
			// NOTE: AddMember runs inside the per-lobby gate, so timing + slot determination can no
			// longer result in two concurrent joins picking the same slot.
			return await RunExclusiveAsync(async () =>
			{
				if (State != ELobbyState.GAME_SETUP)
				{
					return false;
				}

				// NOTE: this must be inside the lock, otherwise two concurrent joins for the same user can both pass
				// the check and end up occupying two slots
				LobbyMember? existingMember = GetMemberFromUserID(playerSession.m_UserID);
				if (existingMember != null) // we're already in this lobby
				{
					return false;
				}

				// find first open slot
				bool bFoundSlot = false;
				UInt16 slotIndex = 0;
				foreach (var memberEntry in Members)
				{
					if (memberEntry.SlotState == EPlayerType.SLOT_OPEN)
					{
						// found a gap, use this slot index
						bFoundSlot = true;
						break;
					}
					++slotIndex;
				}

				if (!bFoundSlot)
				{
					return false;
				}

                // Check social requirements (dont allow blocked in, and check friends only)
                // SOCIAL: If the lobby owner has source user blocked, remove the lobby
				// NOTE: Only check this for custom match, quick match checks it during matchmaking bucket stage
				if (LobbyType == ELobbyType.CustomGame)
				{
					SharedUserData? lobbyOwnerSharedData = WebSocketManager.GetSharedDataForUser(Owner); // owner must be a game client

					if (lobbyOwnerSharedData != null)
                    {
                        // dont allow join if blocked
                        if (lobbyOwnerSharedData.GetSocialContainer().Blocked.Contains(playerSession.m_UserID))
                        {
                            return false;
                        }

                        // check joinability
                        if (LobbyJoinability == ELobbyJoinability.FriendsOnly)
                        {
                            // If it's friends only, return false if they aren't friends
                            if (!lobbyOwnerSharedData.GetSocialContainer().Friends.Contains(playerSession.m_UserID))
                            {
                            return false;
                            }
                        }
                    }
                }

            // de dupe names
            string strOriginalDisplayName = strDisplayName;
			int dupesSeen = 0;
			string strNameLower = strDisplayName.ToLower();
			foreach (var memberEntry in Members)
			{
				if (memberEntry.DisplayNameNotDeduped.ToLower() == strNameLower)
				{
					++dupesSeen;
				}
			}

			if (dupesSeen > 0)
			{
				strDisplayName = String.Format("{0} ({1})", strDisplayName, dupesSeen);
			}

			// only apply lobby prefs if not QM
			LobbyMember? newMember = null;
			if (LobbyType == ELobbyType.CustomGame)
			{

				// if vanilla teams, dont apply favorite
				int sideToUse = lobbyPrefs.favorite_side;
				if (IsVanillaTeamsOnly)
				{
					sideToUse = -1;
				}

				// if our preferred color is already in use, revert to random
				int colorToUse = lobbyPrefs.favorite_color;
				foreach (var memberEntry in Members)
				{
					// NOTE: only occupied slots matter - empty/closed placeholder slots have Color 0, which would
					// otherwise always force players who prefer color 0 onto a random color
					if (memberEntry.IsHuman() && memberEntry.Color == lobbyPrefs.favorite_color)
					{
						colorToUse = -1;
						break;
					}
				}

				newMember = new LobbyMember(this, playerSession, playerSession.m_UserID, strDisplayName, strOriginalDisplayName, userPreferredPort, sideToUse, colorToUse, -1, EPlayerType.SLOT_PLAYER, slotIndex, bHasMap);
			}
			else
			{
				// NOTE: In quick match, we need to pick their team, client doesn't do it for us.
				int[] allowedTeams =
				[
					2, // USA
					3, // CHINA
					4, // GLA
					5, // USA Super Weapon
					6, // USA Laser
					7, // USA Airforce
					8, // China Tank
					9, // China Infantry
					10, // China Nuke
					11, // GLA Toxin
					12, // GLA Demo
					13 // GLA Stealth
				];

				int sideToUse = allowedTeams[Random.Shared.Next(0, allowedTeams.Length)];

				// team is random for now, matchmaker will assign teams on start
				newMember = new LobbyMember(this, playerSession, playerSession.m_UserID, strDisplayName, strOriginalDisplayName, userPreferredPort, sideToUse, -1, -1, EPlayerType.SLOT_PLAYER, slotIndex, bHasMap);
			}

			Members[slotIndex] = newMember;
			TimeMemberLeft[playerSession.m_UserID] = DateTime.UnixEpoch;

			// Lobby members leave public-room presence.
			playerSession.TryUpdateSessionNetworkRoom(-1);

			playerSession.UpdateSessionLobbyID(LobbyID);

			// START NETWORK SIGNALLING
			// send all existing player to new player and vice-versa
			foreach (LobbyMember memberEntry in Members)
			{
				if (memberEntry != newMember) // NOT us
				{
					if (memberEntry.GetSession().TryGetTarget(out UserSession? remoteSession))
					{
						if (playerSession != null)
						{
							// send signal start to joining player
							WebSocketMessage_NetworkStartSignalling joiningPlayerMsg = new WebSocketMessage_NetworkStartSignalling();
							joiningPlayerMsg.msg_id = (int)EWebSocketMessageID.NETWORK_CONNECTION_START_SIGNALLING;
							joiningPlayerMsg.lobby_id = LobbyID;
							joiningPlayerMsg.user_id = memberEntry.UserID;
							joiningPlayerMsg.preferred_port = memberEntry.Port;
							joiningPlayerMsg.middleware_id = memberEntry.MiddlewareUserID;
							playerSession.QueueWebsocketSend(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(joiningPlayerMsg)));

							// send register player
							WebSocketMessage_ACRegisterPlayer joiningPlayerACMsg = new WebSocketMessage_ACRegisterPlayer();
							joiningPlayerACMsg.msg_id = (int)EWebSocketMessageID.AC_REGISTER_PLAYER;
							joiningPlayerACMsg.user_id = memberEntry.UserID;
							joiningPlayerACMsg.mwid = memberEntry.MiddlewareUserID;
							playerSession.QueueWebsocketSend(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(joiningPlayerACMsg)));
						}

						if (remoteSession != null)
						{
							// send the reverse to the existing player
							WebSocketMessage_NetworkStartSignalling existingPlayerMsg = new WebSocketMessage_NetworkStartSignalling();
							existingPlayerMsg.msg_id = (int)EWebSocketMessageID.NETWORK_CONNECTION_START_SIGNALLING;
							existingPlayerMsg.lobby_id = LobbyID;
							existingPlayerMsg.user_id = playerSession.m_UserID;
							existingPlayerMsg.preferred_port = userPreferredPort;
							existingPlayerMsg.middleware_id = playerSession.GetMiddlewareID();
							remoteSession.QueueWebsocketSend(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(existingPlayerMsg)));

							// send register player
							WebSocketMessage_ACRegisterPlayer existingPlayerACMsg = new WebSocketMessage_ACRegisterPlayer();
							existingPlayerACMsg.msg_id = (int)EWebSocketMessageID.AC_REGISTER_PLAYER;
							existingPlayerACMsg.user_id = playerSession.m_UserID;
							existingPlayerACMsg.mwid = playerSession.GetMiddlewareID();
							remoteSession.QueueWebsocketSend(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(existingPlayerACMsg)));
						}
					}
				}
			}
			// END NETWORK SIGNALLING

			// Notify lobby members and room browsers.
			DirtyRetransmitLobbyList();

			Console.WriteLine("User {0} joined lobby {1}: {2} (Slot was {3})", playerSession.m_UserID, LobbyID, true, slotIndex);
			return true;
			});
		}

		internal Task<bool> TryMarkCompleteIfEmptyAsync(long? expectedOwner = null, bool setupOnly = false) =>
			RunExclusiveAsync(() =>
			{
				if ((expectedOwner.HasValue && Owner != expectedOwner.Value) || (setupOnly && State != ELobbyState.GAME_SETUP)
					|| GetNumberOfHumans() != 0) return Task.FromResult(false);
				State = ELobbyState.COMPLETE;
				DirtyRetransmitLobbyList();
				return Task.FromResult(true);
			});

		public void SendPeerTeardownToDepartingMember(LobbyMember departingMember)
		{
			if (!departingMember.GetSession().TryGetTarget(out UserSession? departingSession) || departingSession == null)
			{
				return;
			}

			foreach (LobbyMember remoteMember in Members)
			{
				if (remoteMember.SlotState != EPlayerType.SLOT_PLAYER || remoteMember.UserID == departingMember.UserID)
				{
					continue;
				}

				WebSocketMessage_ACDeregisterPlayer remotePlayerAcMsg = new WebSocketMessage_ACDeregisterPlayer();
				remotePlayerAcMsg.msg_id = (int)EWebSocketMessageID.AC_DEREGISTER_PLAYER;
				remotePlayerAcMsg.user_id = remoteMember.UserID;
				remotePlayerAcMsg.mwid = remoteMember.MiddlewareUserID;
				departingSession.QueueWebsocketSend(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(remotePlayerAcMsg)));

				if (State != ELobbyState.INGAME)
				{
					WebSocketMessage_NetworkDisconnectPlayer remotePlayerMsg = new WebSocketMessage_NetworkDisconnectPlayer();
					remotePlayerMsg.msg_id = (int)EWebSocketMessageID.NETWORK_CONNECTION_DISCONNECT_PLAYER;
					remotePlayerMsg.lobby_id = LobbyID;
					remotePlayerMsg.user_id = remoteMember.UserID;
					departingSession.QueueWebsocketSend(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(remotePlayerMsg)));
				}
			}
		}

		public async Task RemoveMember(LobbyMember member)
		{
			// Matchmaking cancellation and the client's explicit lobby leave can arrive concurrently.
			// Claim the slot once, and run host migration in the same critical section as the slot
			// clear, so teardown, host migration, and destruction callbacks stay atomic and idempotent
			// (previously DoHostMigration ran after this gate was released, so it could interleave
			// with a concurrent AddMember/RemoveMember and observe a half-updated Members/Owner).
			bool bRemoved = await RunExclusiveAsync(() =>
			{
				if (member.SlotIndex < 0
					|| member.SlotIndex >= Members.Length
					|| !ReferenceEquals(Members[member.SlotIndex], member))
				{
					return Task.FromResult(false);
				}

				LobbyMember placeholderMember = new LobbyMember(this, null, -1, String.Empty, String.Empty, 0, -1, -1, -1, EPlayerType.SLOT_OPEN, member.SlotIndex, true);
				Members[member.SlotIndex] = placeholderMember;
				TimeMemberLeft[member.UserID] = DateTime.UtcNow;

				OnAfterPlayerLeftLocked(member.UserID);

				return Task.FromResult(true);
			});

			if (!bRemoved)
			{
				return;
			}

			// TODO_LOBBY: Optimize this
			Int64 UserID = member.UserID;
			Console.WriteLine("User {0} left lobby {1}", UserID, LobbyID);

			// AC dergister
			WebSocketMessage_ACDeregisterPlayer remotePlayerAcMsg = new WebSocketMessage_ACDeregisterPlayer();
			remotePlayerAcMsg.msg_id = (int)EWebSocketMessageID.AC_DEREGISTER_PLAYER;
			remotePlayerAcMsg.user_id = member.UserID;
			remotePlayerAcMsg.mwid = member.MiddlewareUserID;
			foreach (LobbyMember remoteMember in Members)
			{
				if (remoteMember.GetSession().TryGetTarget(out UserSession? remoteSession))
				{
					if (remoteSession != null)
					{
						Console.WriteLine("Sent AC deregister for user {0} to user {1}", member.UserID, remoteMember.UserID);
						remoteSession.QueueWebsocketSend(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(remotePlayerAcMsg)));
					}
				}
			}

			// send signal to disconnect (only if not ingame, ingame we let the client handle it so a service disconnect doesnt end the game)
			if (State != ELobbyState.INGAME)
			{
				WebSocketMessage_NetworkDisconnectPlayer remotePlayerMsg = new WebSocketMessage_NetworkDisconnectPlayer();
				remotePlayerMsg.msg_id = (int)EWebSocketMessageID.NETWORK_CONNECTION_DISCONNECT_PLAYER;
				remotePlayerMsg.lobby_id = LobbyID;
				remotePlayerMsg.user_id = member.UserID;

				// START NETWORK DISCONNECT
				foreach (LobbyMember remoteMember in Members)
				{
					if (remoteMember.GetSession().TryGetTarget(out UserSession? remoteSession))
					{
						if (remoteSession != null)
						{
							Console.WriteLine("Sent network disconnect for user {0} to user {1}", member.UserID, remoteMember.UserID);
							remoteSession.QueueWebsocketSend(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(remotePlayerMsg)));
						}
					}
				}
				// END NETWORK DISCONNECT
			}

			DirtyRetransmitLobbyList();
		}

		public int GetNumberOfHumans()
		{
			int numHumanMembers = 0;
			foreach (LobbyMember memberEntry in Members)
			{
				if (memberEntry.SlotState == EPlayerType.SLOT_PLAYER) // we only care about human members, AI can't play alone
				{
					++numHumanMembers;
				}
			}

			return numHumanMembers;
		}

		public void GetParticipantBreakdown(out int numHumans, out int numAI, out int numOpen, out int numClosed)
		{
			numHumans = 0;
			numAI = 0;
			numOpen = 0;
			numClosed = 0;

			foreach (LobbyMember memberEntry in Members)
			{
				if (memberEntry.SlotState == EPlayerType.SLOT_OPEN)
				{
					++numOpen;
				}
				else if (memberEntry.SlotState == EPlayerType.SLOT_CLOSED)
				{
					++numClosed;
				}
				else if (memberEntry.SlotState == EPlayerType.SLOT_EASY_AI || memberEntry.SlotState == EPlayerType.SLOT_MED_AI || memberEntry.SlotState == EPlayerType.SLOT_BRUTAL_AI)
				{
					++numAI;
				}
				else if (memberEntry.SlotState == EPlayerType.SLOT_PLAYER)
				{
					++numHumans;
				}
			}
		}

		public void DirtyRetransmit()
		{
			Interlocked.Exchange(ref m_lobbyUpdatePending, 1);
		}

		public void DirtyRetransmitLobbyList()
		{
			DirtyRetransmit();
			Interlocked.Exchange(ref m_lobbyListUpdatePending, 1);
		}

		public async Task DirtyRetransmitToSingleMember(Int64 targetUserID)
		{
			var session = WebSocketManager.GetSessionFromUser(targetUserID, EUserSessionType.GameClient); // lobby member must be a game client
			if (session != null)
			{
				Console.WriteLine("[DIRTY LOBBY] Sending WS lobby update for lobby {0}", LobbyID);

				WebSocketMessage_CurrentLobbyUpdate lobbyUpdate = new WebSocketMessage_CurrentLobbyUpdate();
				lobbyUpdate.msg_id = (int)EWebSocketMessageID.LOBBY_CURRENT_LOBBY_UPDATE;
				byte[] bytesJSON = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(lobbyUpdate));

				session.QueueWebsocketSend(bytesJSON);
			}
		}

		// players and observers of a running match never message each other privately
		public bool InStartedMatchWith(Int64 a, Int64 b) =>
			State == ELobbyState.INGAME && GetMemberFromUserID(a) != null && GetMemberFromUserID(b) != null;

		// a group line from a running match is refused when it would reach someone else in that match
		public bool InStartedMatchWithAny(Int64 author, IEnumerable<Int64> others) =>
			others.Any(other => other != author && InStartedMatchWith(author, other));

		public LobbyMember? GetMemberFromUserID(Int64 user_id)
		{
			foreach (LobbyMember memberEntry in Members)
			{
				if (memberEntry.UserID == user_id && memberEntry.SlotState == EPlayerType.SLOT_PLAYER)
				{
					return memberEntry;
				}
			}
			return null;
		}

		public LobbyMember? GetMemberFromSlot(int slotIndex)
		{
			if (slotIndex >= 0 && slotIndex < Members.Length)
			{
				return Members[slotIndex];
			}

			return null;
		}

		private static String FixMapPathForGame(string strMapPath)
		{
			strMapPath = String.Format(@"{0}\{1}", Path.GetFileNameWithoutExtension(strMapPath), strMapPath);
			return strMapPath;
		}

		public async Task UpdateMap(AppDbContext _db, string strMap, string strMapPath, bool bOfficialMap, int newMaxPlayers)
		{
			int oldMaxPlayers = MaxPlayers;
			MapName = strMap;
			MapPath = FixMapPathForGame(strMapPath);
			IsMapOfficial = bOfficialMap;

			// close any slots that were open and now below the max, open anything not already occupied, up to new max
			foreach (var slot in Members)
			{
				if (slot.SlotIndex < newMaxPlayers)
				{
					if (slot.SlotState == EPlayerType.SLOT_CLOSED)
					{
						slot.SetPlayerSlotState(EPlayerType.SLOT_OPEN);
					}
				}

				if (slot.SlotIndex >= newMaxPlayers)
				{
					if (slot.SlotState == EPlayerType.SLOT_OPEN)
					{
						slot.SetPlayerSlotState(EPlayerType.SLOT_CLOSED);
					}
				}
			}

			// only if official, since we cant guarantee if they log in on another machine that the map is installed
			if (bOfficialMap)
			{
				await Database.Users.SetFavorite_Map(_db, Owner, strMapPath);
			}

			DirtyRetransmitLobbyList();
		}

		public async Task UpdateStartingCash(AppDbContext _db, UInt32 newStartingCash)
		{
			StartingCash = newStartingCash;

			await Database.Users.SetFavorite_StartingMoney(_db, Owner, (int)newStartingCash);

			DirtyRetransmitLobbyList();
		}

		public async Task UpdateLimitSuperweapons(AppDbContext _db, bool bLimitSuperweapons)
		{
			IsLimitSuperweapons = bLimitSuperweapons;

			await Database.Users.SetFavorite_LimitSuperweapons(_db, Owner, bLimitSuperweapons);

			DirtyRetransmitLobbyList();
		}

		public void ForceReady()
		{
			foreach (var member in Members)
			{
				member.SetReadyState(true);
			}

			DirtyRetransmit();
		}

		private int m_cachedAtStart_numHumans = -1;
		private int m_cachedAtStart_numOpen = -1;
		private int m_cachedAtStart_numClosed = -1;
		private int m_cachedAtStart_numAI = -1;

        // TODO: Really, client also shouldnt upload data we arent going to process in this situation, its wasteful
        public bool WasPVPAtStart()
		{
			// debug
#if DEBUG
			return true;
#endif

			// use cached data, we can call this after people left etc

			// We are a PVP lobby if we have > 1 human, and 0 AI
			bool bWasPVP = m_cachedAtStart_numHumans > 1 && m_cachedAtStart_numAI == 0;
			return bWasPVP;
		}

		public bool HadAIAtStart()
		{
			// debug
#if DEBUG
			return false;
#endif

			// use cached data, we can call this after people left etc
			return m_cachedAtStart_numAI > 0;
		}

		public async Task UpdateState(ELobbyState state)
		{
			await RunExclusiveAsync(() =>
			{
				State = state;
				return Task.CompletedTask;
			});

			// if start, init our AC probe
			if (state == ELobbyState.INGAME)
			{
				// cache starting data, we use this later in replay/ss upload
				GetParticipantBreakdown(out int numHumans, out int numAI, out int numOpen, out int numClosed);
				m_cachedAtStart_numHumans = numHumans;
				m_cachedAtStart_numOpen = numOpen;
				m_cachedAtStart_numClosed = numClosed;
				m_cachedAtStart_numAI = numAI;

				// lobby cant have AI and must have at least 2 human players at some point
				if (WasPVPAtStart() && !HadAIAtStart())
				{
					try
					{
						// create placeholder
						using var scope = ServiceLocator.Services.CreateScope();
						var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
						await using var db = await factory.CreateDbContextAsync();
						await Database.MatchHistory.CreatePlaceholderMatchHistory(db, this);
					}
					catch (Exception ex)
					{
						Console.WriteLine($"[ERROR] UpdateState placeholder creation failed: {ex.Message}");
						SentrySdk.CaptureException(ex);
					}

					// calculate first probe time
					CalculateNextProbeTime(true);
				}
				else
				{
					// disable probes
					m_NextProbe = 0;
				}


			}

			DirtyRetransmitLobbyList();
		}

		public void UpdateJoinability(ELobbyJoinability newJoinability)
		{
			if (LobbyType == ELobbyType.CustomGame && LobbyJoinability != newJoinability)
			{
				LobbyJoinability = newJoinability;
				DirtyRetransmitLobbyList();
			}
		}

		public void UpdateName(string name)
		{
			if (Name != name)
			{
				Name = name;
				DirtyRetransmitLobbyList();
			}
		}

		// the lobby list shows the camera height too
		public void UpdateMaxCameraHeight(UInt16 maxCamHeight)
		{
			if (maxCamHeight >= RealtimeHub.MinCameraHeight && maxCamHeight <= RealtimeHub.MaxCameraHeight)
			{
				MaximumCameraHeight = maxCamHeight;
				DirtyRetransmitLobbyList();
			}
		}

		// favourites holds the lobby preferences of the human members, a member without them falls back to random
		public void UpdateVanillaTeams(bool bVanillaTeams, IReadOnlyDictionary<Int64, UserLobbyPreferences>? favourites = null)
		{
			IsVanillaTeamsOnly = bVanillaTeams;
			DirtyRetransmitLobbyList();
		}

		public void UpdateAllowObservers(bool bAllowObservers, IReadOnlyDictionary<Int64, UserLobbyPreferences>? favourites = null)
		{
			AllowObservers = bAllowObservers;
			DirtyRetransmitLobbyList();
		}

		public void ResetReadyStates()
		{
			foreach (LobbyMember member in Members)
			{
				member.SetReadyState(false);
			}

			DirtyRetransmit();
		}

	}
	public partial class LobbyMember
	{
		public Int64 UserID { get; private set; } = -999999;
		public string DisplayName { get; private set; } = "";

		[JsonIgnore]
		public int NameTag { get; private set; }

		[JsonIgnore]
		public string DisplayNameNotDeduped { get; set; } = ""; // internal only, used for determining dedupe counts

		private bool m_Ready;
		public bool IsReady
		{
			get
			{
				// host is always ready
				if (SlotIndex == 0)
				{
					return true;
				}

				// AI is always ready
				if (IsAI())
				{
					return true;
				}

				return m_Ready;
			}
			set { m_Ready = value; }
		}

		public UInt16 Port { get; private set; } = 0;

		public void UpdateSlotIndex(UInt16 index)
		{
			SlotIndex = index;
		}
		public int Side { get; private set; } = 0;
		public int Team { get; private set; } = -1;
		public int Color { get; private set; } = 0;
		public int StartingPosition { get; private set; } = 0;
		public bool HasMap { get; private set; } = false;

		public MapSuggestionLimit MapSuggestions { get; } = new();

		public EPlayerType SlotState { get; private set; } = 0;
		public UInt16 SlotIndex { get; private set; } = 0;
		public string Region { get; private set; } = "Unknown";
		public string MiddlewareUserID { get; private set; } = String.Empty;

		[JsonIgnore] // cant serialize refs
		private WeakReference<Lobby?> CurrentLobby = new(null);

		[JsonIgnore]
		private WeakReference<UserSession?> PlayerSession = new(null);

		public WeakReference<UserSession?> GetSession()
		{
			return PlayerSession;
		}

		public LobbyMember(Lobby owningLobby, UserSession? owningSession, Int64 UserID_in, string DisplayName_in, string strUndedupedDisplayName, UInt16 Port_in, int Side_in, int Color_in, int StartingPosition_in, EPlayerType SlotState_in, UInt16 SlotIndex_in, bool bHasMap_in)
		{
			CurrentLobby = new WeakReference<Lobby?>(owningLobby);
			PlayerSession = new WeakReference<UserSession?>(owningSession);

			UserID = UserID_in;
			DisplayName = DisplayName_in;
			DisplayNameNotDeduped = strUndedupedDisplayName;
			Port = Port_in;
			Side = Side_in;
			Color = Color_in;
			StartingPosition = StartingPosition_in;
			HasMap = bHasMap_in;
			SlotState = SlotState_in;
			SlotIndex = SlotIndex_in;

			// default slots are created with null
			if (owningSession != null)
			{
				MiddlewareUserID = owningSession.GetMiddlewareID();
			}
			else
			{
				MiddlewareUserID = String.Empty;
			}

			IsReady = false;
			Region = owningSession == null ? "Unknown" : owningSession.GetFullContinentName();
		}

		public bool IsHuman() {  return SlotState == EPlayerType.SLOT_PLAYER; }
		public bool IsAI() { return SlotState == EPlayerType.SLOT_EASY_AI || SlotState == EPlayerType.SLOT_MED_AI || SlotState == EPlayerType.SLOT_BRUTAL_AI; }

		private void DirtyRetransmit()
		{
			CurrentLobby.TryGetTarget(out Lobby? lobby);
			lobby?.DirtyRetransmit();
		}

		private void DirtyRetransmitLobbyList()
		{
			CurrentLobby.TryGetTarget(out Lobby? lobby);
			lobby?.DirtyRetransmitLobbyList();
		}

		public void SetReadyState(bool bReady)
		{
			IsReady = bReady;

			DirtyRetransmit();
		}

		public void SetPlayerSlotState(EPlayerType newState)
		{
			SlotState = newState;

			// AI is always ready
			if (IsAI())
			{
				IsReady = true;
			}

			DirtyRetransmitLobbyList();
		}

		public async Task UpdateSide(AppDbContext _db, int newSide, int start_pos)
		{
			Side = newSide;

			await Database.Users.SetFavorite_Side(_db, UserID, newSide);

			DirtyRetransmit();
		}

		public async Task UpdateSide(AppDbContext _db, int newSide)
		{
			Side = newSide;

			DirtyRetransmit();
		}

		public async Task UpdateColor(AppDbContext _db, int newColor)
		{
			Color = newColor;
			await Database.Users.SetFavorite_Color(_db, UserID, newColor);

			DirtyRetransmit();
		}

		public void SetSide(int newSide)
		{
			Side = newSide;
			DirtyRetransmit();
		}

		public void SetColor(int newColor)
		{
			Color = newColor;
			DirtyRetransmit();
		}

		public void UpdateStartPos(int startpos)
		{
			StartingPosition = startpos;

			DirtyRetransmit();
		}

		public void UpdateTeam(int team)
		{
			Team = team;

			DirtyRetransmit();
		}

		public void UpdateHasMap(bool bHasMap)
		{
			HasMap = bHasMap;

			DirtyRetransmit();
		}

		// Only the member's own SetReady goes through here, host driven resets use SetReadyState and start no cooldown
		public bool TryChangeReady(bool ready, DateTimeOffset now, out long retryAfterMs)
		{
			retryAfterMs = 0;
			if (ready == IsReady)
			{
				return true;
			}
			SetReadyState(ready);
			return true;
		}
	}

	public enum ELobbyType
	{
		CustomGame = 0,
		QuickMatch = 1
	}

	public enum EKnownAnticheatID
	{
		NONE = -1,
		GO_INTEGRATED_AC = 0,
		EASY_ANTICHEAT = 9481
	}


	public partial class LobbyManager
	{
		private ConcurrentDictionary<Int64, Lobby> m_dictLobbies = new();

		private Int64 m_NextLobbyID = 0;

		// Concurrent CreateLobby calls (e.g. a custom lobby and a QuickMatch allocation racing) must never be
		// handed the same ID. Interlocked.Increment returns the post-increment value, so subtracting 1 keeps
		// the original "starts at 0" sequence while making the read-and-bump atomic.
		// Internal (not private) so it is unit-testable via InternalsVisibleTo without needing the rest of
		// CreateLobby's database dependencies.
		internal Int64 GenerateNextLobbyID()
		{
			return Interlocked.Increment(ref m_NextLobbyID) - 1;
		}

		private readonly IServiceProvider _services;

		public LobbyManager(IServiceProvider services)
		{
			_services = services;
        }

        public async Task Cleanup()
		{
			// Remove any lobby that has 0 members and has been around for a bit (enough time for host to join)
			List<Lobby> lstLobbiesToRemove = new List<Lobby>();
			foreach (var kvPair in m_dictLobbies)
			{
				Lobby iterLobby = kvPair.Value;

				TimeSpan timeSinceCreated = DateTime.UtcNow.Subtract(iterLobby.TimeCreated);
				if (iterLobby.GetNumberOfHumans() == 0 && timeSinceCreated.TotalMinutes >= 1.0)
				{
                    Console.WriteLine("Garbage collecting lobby {0}", iterLobby.LobbyID);

					// mark for removal
					lstLobbiesToRemove.Add(iterLobby);
				}
			}

			foreach (Lobby lobbyToRemove in lstLobbiesToRemove)
			{
                // remove it, also commit it + update leaderboard
                await DeleteLobby(lobbyToRemove);
            }
		}

		// Lobbies that asked to be destroyed from a synchronous event callback. They are deleted from the tick loop so
		// the delete is properly awaited and its exceptions are observed (an `async void` handler would let a failure
		// escape unobserved and leave the lobby leaked in m_dictLobbies forever).
		private readonly ConcurrentQueue<Lobby> m_queueLobbiesNeedingDestroyed = new();

		private void HandleLobbyNeedsDestroyed(Lobby lobby)
		{
			m_queueLobbiesNeedingDestroyed.Enqueue(lobby);
		}

		public async Task ProcessLobbiesNeedingDestroyed()
		{
			while (m_queueLobbiesNeedingDestroyed.TryDequeue(out Lobby? lobbyToDestroy))
			{
				if (lobbyToDestroy == null)
				{
					continue;
				}

				try
				{
					await DeleteLobby(lobbyToDestroy);
				}
				catch (Exception ex)
				{
					Console.WriteLine($"[ERROR] Failed to destroy lobby {lobbyToDestroy.LobbyID}: {ex}");
					SentrySdk.CaptureException(ex);
				}
			}
		}

		public async Task<Int64> CreateLobby(AppDbContext _db, UserSession owningSession, string strOwnerDisplayName, string strName, string strMapName, string strMapPath, bool bMapOfficial, int maxPlayers, string HostIPAddr,
			UInt16 hostPreferredPort, bool bVanillaTeams, bool bTrackStats, UInt32 default_starting_cash, bool bPassworded, String strPassword, Int16 parentNetworkRoom, bool bAllowObservers,
			UInt16 maxCamHeight, UInt32 exe_crc, UInt32 ini_crc, ELobbyType lobbyType, EKnownAnticheatID anticheatID)
		{
			Console.WriteLine("Created lobby");
			// cant own two lobbies at once, unless in gameplay
			await CleanupUserLobbiesNotStarted(owningSession.m_UserID);

			Console.WriteLine("[Source 3] User {0} Leave Any Lobby", owningSession.m_UserID);
			await this.LeaveAnyLobby(owningSession.m_UserID);

			int rng_seed = new Random().Next();

			Int64 newLobbyID = GenerateNextLobbyID();

			// load and apply user preferences (custom game only)
			bool bLimitSuperweapons = false;
			UInt32 starting_cash = default_starting_cash;
			if (lobbyType == ELobbyType.CustomGame)
			{
				UserLobbyPreferences? lobbyPrefs = await Database.Users.GetUserLobbyPreferences(_db, owningSession.m_UserID);
				bLimitSuperweapons = lobbyPrefs != null ? lobbyPrefs.favorite_limit_superweapons : false; // limit superweapons (NOTE: not present in clientside create lobby UI)

				// sane defaults
				if (lobbyPrefs != null && lobbyPrefs.favorite_starting_money > 0)
				{
					starting_cash = (uint)lobbyPrefs.favorite_starting_money;
				}
			}

			Lobby newLobby = new Lobby(newLobbyID, owningSession, strName, ELobbyState.GAME_SETUP, strMapName, strMapPath, bVanillaTeams, starting_cash, bLimitSuperweapons, bTrackStats, bPassworded, strPassword, bMapOfficial, rng_seed, parentNetworkRoom, bAllowObservers, maxCamHeight, exe_crc, ini_crc, maxPlayers, lobbyType, anticheatID);
			m_dictLobbies[newLobbyID] = newLobby;

			newLobby.OnLobbyNeedsDestroyed += HandleLobbyNeedsDestroyed;

			if (lobbyType != ELobbyType.QuickMatch) // QuickMatch clients join after allocation.
			{
				await JoinLobby(_db, newLobby, owningSession, strOwnerDisplayName, hostPreferredPort, true);
			}

			// Send initial lobby state and invalidate room listings.
			newLobby.DirtyRetransmitLobbyList();

			return newLobbyID;
		}

		public async Task Tick()
		{
			foreach (var kvPair in m_dictLobbies)
			{
				await kvPair.Value.Tick();
			}
		}

		public async Task<bool> JoinLobby(AppDbContext _db, Lobby lobby, UserSession playerSession, string strDisplayName, UInt16 userPreferredPort, bool bHasMap)
		{
			UserLobbyPreferences? lobbyPrefs = await Database.Users.GetUserLobbyPreferences(_db, playerSession.m_UserID);

			if (lobbyPrefs != null)
			{
				bool bAdded = await lobby.AddMember(playerSession, strDisplayName, userPreferredPort, bHasMap, lobbyPrefs);
				return bAdded;
			}

			return false;
		}

		public int GetNumLobbies()
		{
			return m_dictLobbies.Count;
		}

		public async Task CleanupUserLobbiesNotStarted(Int64 UserID)
		{
			List<Lobby> ownedLobbies = GetPlayerOwnedLobbies(UserID);
			foreach (Lobby ownedLobby in ownedLobbies)
			{
				if (ownedLobby.State == ELobbyState.GAME_SETUP) // only those in setup, in game games can continue
				{
					await DeleteLobby(ownedLobby);
				}
			}
		}

		public List<Lobby> GetAllLobbies(Int16 selectedRoomID, bool bIncludePassword, bool bAllowInSetup, bool bAllowInGame, bool bAllowCompleted, bool bIncludeAllNetworkRooms)
		{
			List<Lobby> listLobbies = new List<Lobby>();
			foreach (var kvp in m_dictLobbies)
			{
				Lobby lobby = kvp.Value;
				if (!bIncludeAllNetworkRooms && !RoomCatalog.CanViewLobby(selectedRoomID, lobby.NetworkRoomID))
				{
					continue;
				}

				bool bMeetsCriteria = true;
				if (lobby.IsPassworded && !bIncludePassword)
				{
					bMeetsCriteria = false;
				}

				// don't allow quickmatch to show
				if (lobby.LobbyType == ELobbyType.QuickMatch)
				{
					bMeetsCriteria = false;
				}

				if (lobby.State == ELobbyState.GAME_SETUP && !bAllowInSetup)
				{
					bMeetsCriteria = false;
				}

				if (lobby.State == ELobbyState.INGAME && !bAllowInGame)
				{
					bMeetsCriteria = false;
				}

				if (lobby.State == ELobbyState.COMPLETE && !bAllowCompleted)
				{
					bMeetsCriteria = false;
				}

				if (bMeetsCriteria)
				{
					listLobbies.Add(lobby);
				}
			}

			return listLobbies;
		}

		public IEnumerable<Lobby> GetLobbies() => m_dictLobbies.Values;

		public Lobby? GetLobby(Int64 lobbyID)
		{
			if (m_dictLobbies.TryGetValue(lobbyID, out Lobby? lobby))
			{
				return lobby;
			}

			return null;
		}

		public Lobby? GetLobbyFiltered(Int64 lobbyID, bool bIncludePassword, bool bAllowInSetup, bool bAllowInGame, bool bAllowCompleted)
		{
			if (m_dictLobbies.TryGetValue(lobbyID, out Lobby? lobby))
			{
				bool bMeetsCriteria = true;

				if (lobby.IsPassworded && !bIncludePassword)
				{
					bMeetsCriteria = false;
				}

				if (lobby.State == ELobbyState.GAME_SETUP && !bAllowInSetup)
				{
					bMeetsCriteria = false;
				}

				if (lobby.State == ELobbyState.INGAME && !bAllowInGame)
				{
					bMeetsCriteria = false;
				}

				if (lobby.State == ELobbyState.COMPLETE && !bAllowCompleted)
				{
					bMeetsCriteria = false;
				}

				if (bMeetsCriteria)
				{
					return lobby;
				}
				else
				{
					return null;
				}
			}
			return null;
		}

		public Lobby? GetPlayerParticipantLobby(Int64 userID)
		{
			// TODO_LOBBY: Optimize this, maintain a dictionary of userid
			foreach (Lobby lobbyInst in m_dictLobbies.Values)
			{
				if (lobbyInst.GetMemberFromUserID(userID) != null)
				{
					return lobbyInst;
				}
			}

			return null;
		}

		public List<Lobby> GetPlayerOwnedLobbies(Int64 userID)
		{
			// NOTE: This function doesnt account for games in progress, the callee must process those (the owner can have left and orphaned the session if in-game)
			// TODO_LOBBY: Optimize this, maintain a dictionary of userid
			List<Lobby> lstLobbies = new List<Lobby>();
			foreach (Lobby lobbyInst in m_dictLobbies.Values)
			{
				if (lobbyInst.Owner == userID)
				{
					lstLobbies.Add(lobbyInst);
				}
			}

			return lstLobbies;
		}

		public async Task LeaveSpecificLobby(Int64 userID, Int64 lobbyID)
		{
			Lobby? targetLobby = GetLobby(lobbyID);
			if (targetLobby != null)
			{
				LobbyMember? memberEntry = targetLobby.GetMemberFromUserID(userID);
				if (memberEntry != null)
				{
					Console.WriteLine("User {0} Leave Specific Lobby", userID);
					await targetLobby.RemoveMember(memberEntry);
				}
			}
		}

		public async Task LeaveAnyLobby(Int64 userID)
		{
			foreach (Lobby lobbyInst in m_dictLobbies.Values)
			{
				LobbyMember? member = lobbyInst.GetMemberFromUserID(userID);
				if (member != null)
				{
					Console.WriteLine("User {0} Leave Any Lobby", userID);
					await lobbyInst.RemoveMember(member);
				}
			}
		}

		public async Task<bool> DeleteLobby(Lobby lobby)
		{
			try
			{
				using var scope = _services.CreateScope();
				var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
				await using var db = await factory.CreateDbContextAsync();

				if (lobby.State != ELobbyState.COMPLETE)
				{
					await lobby.UpdateState(ELobbyState.COMPLETE);
				}
				// Persist publication before removing the lobby.
				await Database.MatchHistory.FinalizeAndScheduleExternalPublication(db, lobby);

				// delete
				bool bRemoved = m_dictLobbies.Remove(lobby.LobbyID, out _);

				if (bRemoved)
				{
					WebSocketManager.QueueLobbyListUpdateForViewers(lobby.NetworkRoomID);

					lobby.OnLobbyNeedsDestroyed -= HandleLobbyNeedsDestroyed;
				}

				return bRemoved;
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] DeleteLobby failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
				return false;
			}
		}

		public bool IsUserInLobby(Lobby lobby, Int64 user_id)
		{
			LobbyMember? member = lobby.GetMemberFromUserID(user_id);
			return member != null;
		}
	}
}
