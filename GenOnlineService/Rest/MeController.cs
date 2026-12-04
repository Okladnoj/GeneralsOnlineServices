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
using GenOnlineService.OpenApi;
using GenOnlineService.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GenOnlineService.Rest
{
	[ApiController]
	[Authorize(AuthenticationSchemes = SessionTokenHandler.SchemeName)]
	public sealed class MeProfileController : ControllerBase
	{
		private static readonly (EUserSessionType SessionType, SessionKind Kind)[] s_sessionKinds =
		{
			(EUserSessionType.GameClient, SessionKind.Game),
			(EUserSessionType.GameLauncher, SessionKind.Launcher),
			(EUserSessionType.ChatClient, SessionKind.Chat)
		};

		private readonly IDbContextFactory<AppDbContext> m_dbFactory;

		public MeProfileController(IDbContextFactory<AppDbContext> dbFactory)
		{
			m_dbFactory = dbFactory;
		}
	}
}
