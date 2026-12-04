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

using GenOnlineService.Api;
using GenOnlineService.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace GenOnlineService.Realtime
{
	public static class MessageActions
	{
		private const int EvidenceMessages = 10;
		private const int EvidenceCandidates = 200;

		// One player report per reporter and player at a time on this copy, so the open report check holds
		private static readonly SemaphoreSlim[] s_reportLocks = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

		public static async Task<Result<Empty>> DeleteAsync(IDbContextFactory<AppDbContext> dbFactory, Int64 me, string messageText, string? reason, Func<string, Task<Failure?>> requirePermission)
		{
			Failure? failure = await requirePermission(Permissions.ChatDeleteAny);
			if (failure != null)
			{
				return failure.Value;
			}
			if (reason != null && reason.Length > ModerationManager.MaximumReasonLength)
			{
				return SanctionActions.ReasonTooLong();
			}
			if (!RealtimeHub.TryParseMessageID(messageText, out Int64 messageID))
			{
				return Result.Invalid("id");
			}

			ChatMessage row;
			List<long> groupMembers = new();

			string id = messageID.ToString(CultureInfo.InvariantCulture);
			return Result.Success();
		}

		// a report names exactly one of a message and a player; both share the report rate limit
		public static async Task<Result<CreateReportResponse>> ReportAsync(IDbContextFactory<AppDbContext> dbFactory, Int64 me, CreateReportRequest request)
		{
			if (request.Reason != null && request.Reason.Length > Database.Chat.MaximumReasonLength)
			{
				return Result.Fail(ErrorCodes.ModerationReasonTooLong, new { Max = Database.Chat.MaximumReasonLength });
			}
			if (request.MessageId != null && request.UserId != null)
			{
				return Result.Invalid("user_id");
			}

			// a message report is about the message: it is chat, and the message names its own lobby and match
			if (request.Category != null && request.Category != PlayerReportCategories.Chat)
			{
				return Result.Invalid("category");
			}
			if (request.MatchId != null || request.LobbyId != null)
			{
				return Result.Invalid(request.MatchId != null ? "match_id" : "lobby_id");
			}

			if (!RealtimeHub.TryParseMessageID(request.MessageId, out Int64 messageID))
			{
				return Result.Invalid("message_id");
			}

			if (!ReportRateLimiter.TryConsume(me, out long retryAfterMs))
			{
				return Result.Fail(ErrorCodes.RateLimited, new { RetryAfterMs = retryAfterMs });
			}

			await using AppDbContext db = await dbFactory.CreateDbContextAsync();
			ChatMessage? row = await Database.Chat.GetMessage(db, messageID);

			string? reason = String.IsNullOrEmpty(request.Reason) ? null : request.Reason;
			(Database.ReportResult result, long reportID) = await Database.Chat.CreateReport(db, row, me, reason);
			return result == Database.ReportResult.Duplicate ? Result.Fail(ErrorCodes.ReportDuplicate) : Result.Success(new CreateReportResponse { ReportId = reportID });
		}

		private static async Task<bool> BothPlayedAsync(AppDbContext db, long matchID, long me, long player)
		{
			if (matchID <= 0)
			{
				return false;
			}
			MatchHistory_Entry? entry = await Database.MatchHistory.LoadMatchHistoryEntryAsync(db, matchID);
			if (entry == null)
			{
				return false;
			}
			HashSet<long> players = Rest.MatchResponse.UserIdsOf(entry).ToHashSet();
			return players.Contains(me) && players.Contains(player);
		}

		// Up to 10 lines of one match that the reporter saw in game, those to everyone or addressed to the reporter, oldest first
		internal static List<ChatMessage> VisibleMatchLines(IEnumerable<ChatMessage> lines, Int64 reporter, Int64 matchID)
		{
			List<ChatMessage> seen = lines
				.Where(m => m.Kind == ChatMessageKinds.Match && m.MatchID == matchID && (m.Scope == ChatMessageScopes.Everyone || Database.Chat.DecodeMentions(m.Recipients).Contains(reporter)))
				.OrderByDescending(m => m.ID).Take(EvidenceMessages).ToList();
			seen.Reverse();
			return seen;
		}

		// Members who left since still count. Direct: the recipient. Channel: any user (history is public). Group: any other current member, checked by the caller.
		// Lobby: a member when the lobby chat was sent (kept 24 h after its last message), a current member, or a player of its match.
		// The author never reports their own message; the caller checks blocks.
		private static bool ReceivedBy(ChatMessage row, Int64 userID)
		{
			if (row.SenderID == userID)
			{
				return false;
			}

			switch (row.Kind)
			{
				case ChatMessageKinds.Direct:
					return row.RecipientID == userID;
				case ChatMessageKinds.Channel:
					return true;
				case ChatMessageKinds.Lobby:
				{
					Int64 lobbyID = row.LobbyID ?? -1;
					if (LobbyChatAudience.WasMember(lobbyID, userID))
					{
						return true;
					}

					List<UserSession> sessions = WebSocketManager.GetAllDataFromUser(userID);
					return sessions.Any(s => s.currentLobbyID != -1 && s.currentLobbyID == lobbyID)
						|| (row.MatchID is Int64 matchID && matchID > 0 && sessions.Any(s => s.WasPlayerInMatch((UInt64)matchID, out _, out _, out _)));
				}
				default:
					return false;
			}
		}
	}
}
