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

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

// NOTE: Want to allow only a certain token type? use the below:
//		 [Authorize(AuthenticationSchemes = "Basic")]
//		 [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
// Or for a specific claim:
//		[Authorize(Roles = "Admin")] or [Authorize(Policy = "CustomPolicy")]

namespace GenOnlineService.Controllers
{
	public class GET_MonitorDatabase_Result : APIResult
	{
		public override Type GetReturnType()
		{
			return typeof(GET_MonitorDatabase_Result);
		}

		public bool ok { get; set; } = false;
	}

	public class GET_Uptime_Result : APIResult
	{
		public override Type GetReturnType()
		{
			return typeof(GET_Uptime_Result);
		}

		public string start_time { get; set; } = "";
		public string uptime { get; set; } = "";
	}

	public class GET_ActiveUsers_UserEntry
	{
		public string? name { get; set; }
		public string? status { get; set; }
		public KnownClients.EKnownClients? client_id { get; set; }
		public string? duration { get; set; }
	}

	public class GET_ActiveUsers_Result : APIResult
	{
		public override Type GetReturnType()
		{
			return typeof(GET_ActiveUsers_Result);
		}

		public List<GET_ActiveUsers_UserEntry> active_users { get; set; } = new();
	}

	public class GET_BasicStats_Result : APIResult
	{
		public override Type GetReturnType()
		{
			return typeof(GET_BasicStats_Result);
		}

		public int players { get; set; } = new();
		public int lobbies { get; set; } = new();
	}

	public class GET_MyUser_Result : APIResult
	{
		public override Type GetReturnType()
		{
			return typeof(GET_MyUser_Result);
		}

		public Int64 user_id { get; set; } = -1;
		public string display_name { get; set; } = String.Empty;
	}
}
