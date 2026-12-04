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
using GenOnlineService.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.Json;

namespace GenOnlineService.Rest
{
	public sealed record AuditActor
	{
		public long Id { get; init; }
		public string? DisplayName { get; init; }
	}

	public sealed record AuditEvent
	{
		public long Id { get; init; }
		public string Action { get; init; } = "";
		public string ActorKind { get; init; } = "";

		// The stored label, such as "user:42", "cli" or "discord:123"
		public string ActorName { get; init; } = "";

		// Null for the CLI, service accounts and upstream providers
		public AuditActor? Actor { get; init; }

		public string TargetKind { get; init; } = "";
		public long? TargetId { get; init; }

		// With the current display name; null for every other target kind
		public AuditActor? Target { get; init; }
		public string? Reason { get; init; }
		public string Source { get; init; } = "";
		public JsonElement? Details { get; init; }
		public DateTime CreatedAt { get; init; }
	}

	[ApiFixture("get-audit_events.response")]
	public sealed record AuditEventsResponse
	{
		public IReadOnlyList<AuditEvent> AuditEvents { get; init; } = [];
	}

	public sealed record AuditEventsQuery(long? ActorID, long? TargetID, string? Action, long? AfterID, int PerPage, string? TargetKind = null)
	{
		public const int MaximumActionLength = 64;
		public const int MaximumTargetKindLength = 32;
		public const int MaximumPlayerLength = 64;

		public string? Actor { get; init; }
		public string? Target { get; init; }
		public DateTime? From { get; init; }
		public DateTime? To { get; init; }

		public static (AuditEventsQuery? Query, Failure? Failure) Read(HttpRequest request)
		{
			(long? actorID, Failure? actorFailure) = ReadID(request, "actor_id");
			(long? targetID, Failure? targetFailure) = ReadID(request, "target_id");
			(long? afterID, Failure? afterFailure) = ReadID(request, "after_id");
			Failure? failure = actorFailure ?? targetFailure ?? afterFailure;
			if (failure != null)
			{
				return (null, failure);
			}

			(string? action, Failure? actionFailure) = ReadText(request, "action", MaximumActionLength);
			(string? targetKind, Failure? kindFailure) = ReadText(request, "target_kind", MaximumTargetKindLength);
			(string? actor, Failure? actorTextFailure) = ReadText(request, "actor", MaximumPlayerLength);
			(string? target, Failure? targetTextFailure) = ReadText(request, "target", MaximumPlayerLength);
			failure = actionFailure ?? kindFailure ?? actorTextFailure ?? targetTextFailure;
			if (failure != null)
			{
				return (null, failure);
			}

			(DateTime? from, bool fromValid) = StaffMatchActions.ReadTime(request.Query.TryGetValue("from", out var fromText) ? fromText.ToString() : null, endOfDay: false);
			if (!fromValid)
			{
				return (null, Result.Invalid("from"));
			}
			(DateTime? to, bool toValid) = StaffMatchActions.ReadTime(request.Query.TryGetValue("to", out var toText) ? toText.ToString() : null, endOfDay: true);
			if (!toValid)
			{
				return (null, Result.Invalid("to"));
			}

			int perPage = OffsetPage.DefaultPerPage;
			if (request.Query.TryGetValue("per_page", out var perPageText) && (!int.TryParse(perPageText, NumberStyles.None, CultureInfo.InvariantCulture, out perPage) || perPage < 1 || perPage > OffsetPage.MaxPerPage))
			{
				return (null, Result.Invalid("per_page"));
			}

			return (new AuditEventsQuery(actorID, targetID, action, afterID, perPage, targetKind) { Actor = actor?.Trim(), Target = target?.Trim(), From = from, To = to }, null);
		}

		private static (string? Value, Failure? Failure) ReadText(HttpRequest request, string name, int maximumLength)
		{
			if (!request.Query.TryGetValue(name, out var text))
			{
				return (null, null);
			}
			string value = text.ToString();
			return value.Length == 0 || value.Length > maximumLength ? (null, Result.Invalid(name)) : (value, null);
		}

		private static (long? Value, Failure? Failure) ReadID(HttpRequest request, string name)
		{
			if (!request.Query.TryGetValue(name, out var text))
			{
				return (null, null);
			}
			return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long value) && value > 0 ? (value, null) : (null, Result.Invalid(name));
		}
	}

	[ApiController]
	[Authorize(Policy = PermissionPolicies.Prefix + Permissions.AuditRead)]
	public sealed class AuditEventsController : ControllerBase
	{
		private static readonly ILogger s_log = AppLog.For(typeof(AuditEventsController));

		private readonly IDbContextFactory<AppDbContext> m_dbFactory;

		public AuditEventsController(IDbContextFactory<AppDbContext> dbFactory)
		{
			m_dbFactory = dbFactory;
		}

		// shortcut: an offset page reads every row before it and goes uncounted, so offset pages stop at this many rows until the database layer can count and skip
		public const int MaximumOffsetRows = 10000;
	}
}
