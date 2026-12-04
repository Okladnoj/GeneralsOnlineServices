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

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;
using System.Text;

namespace GenOnlineService.Identity
{
	// Server-rendered, no script, so players can fix their account without a central portal.
	public sealed partial class AccountsController
	{
		public const string AccountPath = "/profile";
		private const string RenameField = "display_name";

		[HttpPost("~/profile")]
		public async Task<IActionResult> Rename([FromForm(Name = RenameField)] string? displayName)
		{
			if (!await ValidForm())
			{
				return Expired();
			}
			User? user = await CookieUser();
			if (user == null)
			{
				return SignInForAccount();
			}
			if (user.NameRequiredAt != null)
			{
				return LocalRedirect(WelcomeUrl(AccountPath));
			}

			Realtime.Result<Realtime.Empty> result = await m_names.RenameSelfAsync(user.ID, displayName);

			// the sign-in cookie carries the name, so it is reissued
			User? renamedUser = await m_users.FindByIdAsync(user.ID.ToString(CultureInfo.InvariantCulture));
			if (renamedUser != null)
			{
				await m_signIn.RefreshSignInAsync(renamedUser);
			}
			return LocalRedirect(AccountPath + "?renamed=1");
		}

		private IActionResult SignInForAccount()
			=> Challenge(new AuthenticationProperties { RedirectUri = AccountPath }, IdentityConstants.ApplicationScheme);

		private string NameMessage(string? code) => code switch
		{
			Realtime.ErrorCodes.NameLength => T("Name.Length", Realtime.RealtimeHub.NameMinLength, Realtime.RealtimeHub.NameMaxLength),
			Realtime.ErrorCodes.NameWhitespace => T("Name.Whitespace"),
			Realtime.ErrorCodes.NameReserved => T("Name.Reserved"),
			Realtime.ErrorCodes.NameTaken => T("Name.Taken"),
			_ => T("Name.Invalid")
		};

		private string Day(DateTime value) => AccountsText.Day(value, Culture);

		private async Task<string> AgreementsCard(Int64 userID)
		{
			Dictionary<string, UserAgreement> latest;
			IReadOnlyList<AgreementDocument> owed;
			await using (AppDbContext db = await HttpContext.RequestServices.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContextAsync())
			{
				latest = await Agreements.LatestAsync(db, userID);
				owed = await Agreements.OwedAsync(db, m_settings.Agreements, userID);
			}

			var rows = new StringBuilder();
			foreach (AgreementDocument document in m_settings.Agreements.Required)
			{
				string label = T(document.Name == AgreementsSettings.Rules ? "Account.Agreements.Rules" : "Account.Agreements.Terms");
				var content = new StringBuilder();
				if (latest.TryGetValue(document.Name, out UserAgreement? agreed))
				{
					content.Append(CultureInfo.InvariantCulture, $"<bdi>{WebUtility.HtmlEncode(T("Account.Agreements.Agreed", agreed.Version, Day(agreed.AgreedAt)))}</bdi>");
					if (owed.Contains(document))
					{
						content.Append(PortalLook.Badge(T("Account.Agreements.NewVersion", document.Version!), muted: true));
					}
				}
				else
				{
					content.Append(PortalLook.Badge(T("Account.Agreements.NotAgreed"), muted: true));
				}
				content.Append(' ').Append(ExternalLink(document.Url!, T("Account.Agreements.Read")));
				rows.Append(PortalLook.Row(label, content.ToString()));
			}
			if (m_settings.Agreements.PrivacyUrl != null)
			{
				rows.Append(PortalLook.Muted(ExternalLink(m_settings.Agreements.PrivacyUrl, T("Agreements.PrivacyLink"))));
			}
			string? agree = owed.Count == 0 ? null : PortalLook.LinkButton(AgreementsUrl(AccountPath), T("Account.Agreements.Agree"), outline: false, narrow: true);
			return PortalLook.Card(T("Account.Agreements.Title"), T("Account.Agreements.Description"), rows.ToString(), agree);
		}
	}
}
