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
using GenOnlineService.Names;
using GenOnlineService.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Xunit;

namespace GenOnlineService.Tests
{
	public class RenameTests
	{

		[Fact]
		public void StaffRenameFollowsTheRankRule()
		{
		}

		private sealed class DenyAll : IAuthorizationService
		{
			public List<string> Policies { get; } = new();

			public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) => Task.FromResult(AuthorizationResult.Failed());

			public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName)
			{
				Policies.Add(policyName);
				return Task.FromResult(AuthorizationResult.Failed());
			}
		}

		private static void AssertNeedsModerationRename(IActionResult answer, DenyAll authorization)
		{
			JsonResult json = Assert.IsType<JsonResult>(answer);
			Assert.Equal(403, json.StatusCode);
			ApiError error = Assert.IsType<ApiError>(json.Value);
			Assert.Equal(ErrorCodes.Forbidden, error.Error);
		}

		[Fact]
		public async Task ANameResetNeedsModerationRename()
		{
			DenyAll authorization = new();
		}

	}
}
