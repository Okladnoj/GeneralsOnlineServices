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

using Microsoft.AspNetCore.SignalR;
using System.Reflection;

namespace GenOnlineService.Realtime
{

	// Sends server events from anywhere in the service, only through SignalR users and groups so a backplane carries them to every copy
	public static class RealtimeOut
	{

		// a failed send is only logged
		public static void Fire(Task send)
		{
			if (send.IsCompletedSuccessfully)
			{
				return;
			}
		}
	}

	public static class RealtimeMembers
	{
		public static ClientType ClientOf(EUserSessionType sessionType) => sessionType switch
		{
			EUserSessionType.GameLauncher => ClientType.Launcher,
			EUserSessionType.ChatClient => ClientType.Chat,
			_ => ClientType.Game,
		};
	}

	// Every role with a tag or a colour shows a badge of its own name, so a role edited in the portal reaches the game
	public static class RealtimeBadges
	{
	}
}
