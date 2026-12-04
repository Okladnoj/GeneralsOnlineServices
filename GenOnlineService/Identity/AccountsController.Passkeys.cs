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


namespace GenOnlineService.Identity
{
	// Passkeys are the one place the pages use script: the browser's credential calls cannot be made from a form.
	public sealed partial class AccountsController
	{
		private const string PasskeyScriptPath = "/portal/passkeys.js";
		private const string PasskeyNewPath = "/profile/passkeys/new";
		private const string MethodField = "method";

		private static string PasskeyFormEnd(string submit) => $"<p data-passkey-error class=\"gp-hint\" role=\"alert\" hidden></p>{submit}</form><script src=\"{PortalAssets.Url(PasskeyScriptPath)}\" defer></script>";

		// With a password too the page offers both ways, and the second button says which one was pressed.
		private bool PasskeySignUpRequested()
			=> m_settings.PasskeySignUpOpen() && (!m_settings.PasswordSignUpOpen() || Request.Form[MethodField] == Passkeys.Method);

		// The password button stays first so Enter submits it. The passkey one skips the browser's checks of fields it does not use.
		private string SignUpSubmit(bool withPassword)
		{
			if (!m_settings.PasskeySignUpOpen())
			{
				return PortalLook.Submit(T("SignUp.Submit"));
			}
			string passkey = PortalLook.Submit(T("SignUp.Passkey.Submit"), MethodField, Passkeys.Method, outline: withPassword, icon: "key-round").Replace("<button ", "<button formnovalidate ", StringComparison.Ordinal);
			return withPassword ? PortalLook.Submit(T("SignUp.Submit")) + passkey : passkey;
		}
	}
}
