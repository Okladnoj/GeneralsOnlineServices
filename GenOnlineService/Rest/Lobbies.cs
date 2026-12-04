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

namespace GenOnlineService.Rest
{
	[ApiFixture("get-lobbies.response")]
	public sealed record LobbyListResponse
	{
		public IReadOnlyList<LobbySummary> Lobbies { get; init; } = [];
	}

	// A read only lobby list; clients that need changes use the hub's WatchLobbyList
	[ApiController]
	[Authorize(Policy = AuthPolicies.PlayerSessionOrLobbiesRead)]
	public sealed class LobbiesController : ControllerBase
	{
		private readonly LobbyManager m_lobbyManager;

		public LobbiesController(LobbyManager lobbyManager)
		{
			m_lobbyManager = lobbyManager;
		}
	}
}
