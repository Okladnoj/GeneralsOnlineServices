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
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace GenOnlineService.Rest
{
	[ApiFixture("get-health.response")]
	public sealed record HealthResponse
	{
		public string Status { get; init; } = "ok";
		public string Version { get; init; } = "";
		public DateTime StartedAt { get; init; }
		public long UptimeS { get; init; }
	}

	[ApiFixture("get-liveness.response")]
	public sealed record ProbeResponse
	{
		public string Status { get; init; } = "ok";
	}

	[ApiFixture("get-database.response")]
	public sealed record DatabaseStateResponse
	{
		public bool Ok { get; init; }
	}

	public sealed record ClientCheck
	{
		public string ClientId { get; init; } = "";
		public bool Ok { get; init; }
	}

	[ApiFixture("get-self_check-version.response")]
	public sealed record VersionSelfCheckResponse
	{
		public bool Ok { get; init; }
		public IReadOnlyList<ClientCheck> Clients { get; init; } = [];
	}

	// GitLab names; the edge blocks /-/* for the public
	[ApiController]
	public sealed class OpsController : ControllerBase
	{
		private static readonly ILogger s_log = AppLog.For(typeof(OpsController));
		private static readonly TimeSpan s_databaseTimeout = TimeSpan.FromSeconds(2);

		private readonly IDbContextFactory<AppDbContext> m_dbFactory;

		public OpsController(IDbContextFactory<AppDbContext> dbFactory)
		{
			m_dbFactory = dbFactory;
		}

		private async Task<bool> DatabaseAnswers()
		{
			using var timeout = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted);
			timeout.CancelAfter(s_databaseTimeout);
			try
			{
				await using AppDbContext db = await m_dbFactory.CreateDbContextAsync(timeout.Token);
				await db.ApplicationSettings.AsNoTracking().AnyAsync(timeout.Token);
				return true;
			}
			catch (Exception ex)
			{
				s_log.LogWarning(ex, "Database check failed");
				return false;
			}
		}
	}
}
