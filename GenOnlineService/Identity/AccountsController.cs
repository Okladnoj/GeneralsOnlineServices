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

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace GenOnlineService.Identity
{
	// Not an [ApiController]: cookie sign-in must redirect to the sign-in page instead of answering 401
	[ApiExplorerSettings(IgnoreApi = true)]
	public sealed partial class AccountsController : ControllerBase
	{
		private static readonly ILogger s_log = AppLog.For(typeof(AccountsController));

		private readonly AccountsSettings m_settings;
		private readonly SignInManager<User> m_signIn;
		private readonly UserManager<User> m_users;

		// no return address, or a foreign one: nothing serves /
		private string SafeReturnUrl(string? returnUrl) => !String.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : AccountPath;

		private CultureInfo? m_culture;

		private CultureInfo Culture => m_culture ??= AccountsText.CultureOf(Request);

		private string T(string key) => AccountsText.Get(key, Culture);

		private const string ReturnUrlField = "ReturnUrl";
	}
}
