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

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Security.Cryptography;

namespace GenOnlineService.Identity
{
	// The portal host's own session: it has no sign-in page and asks the login host, as any OAuth client does
	public static class PortalSession
	{
		public const string ClientID = "portal";
		// the name of the sign-in flow at this service's OAuth client, which no upstream provider may carry
		public const string Provider = "go_portal";

		public const string SignInPath = "/session/sign_in";
		public const string CallbackPath = "/session/callback";
		public const string SignOutPath = "/session/sign_out";

		public static string RedirectUri(HostSettings hosts) => hosts.PortalOrigin + CallbackPath;

		public static OAuthClientSettings Client(HostSettings hosts) => new()
		{
			ClientID = ClientID,
			DisplayName = "Generals Online",
			Kind = ClientKinds.App,
			RedirectUris = [RedirectUri(hosts)]
		};
	}

	public sealed partial class AccountsController
	{
		private const string SignOutTicketField = "ticket";

		// one process serves both hosts, so the portal can vouch for a sign-out to the login host without an ID token to keep
		private ITimeLimitedDataProtector SignOutTickets => HttpContext.RequestServices.GetRequiredService<IDataProtectionProvider>().CreateProtector("go_session_sign_out").ToTimeLimitedDataProtector();
	}
}
