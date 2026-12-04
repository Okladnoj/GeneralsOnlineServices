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

using System.Globalization;
using System.Resources;

namespace GenOnlineService.Identity
{
	// English is the neutral resource (AccountsText.resx); de, ru and ar are satellites.
	// The staff pages (/admin) never come here.
	public static class AccountsText
	{
		public static readonly CultureInfo English = CultureInfo.GetCultureInfo("en");

		private static readonly ResourceManager s_resources = new("GenOnlineService.Identity.AccountsText", typeof(AccountsText).Assembly);

		public static CultureInfo Resolve(CultureInfo? culture) => SupportedLanguageOf(culture) ?? English;

		private static CultureInfo? SupportedLanguageOf(CultureInfo? culture)
		{
			return null;
		}

		public static string Get(string key, CultureInfo? culture = null)
			=> s_resources.GetString(key, Resolve(culture)) ?? throw new KeyNotFoundException($"No accounts text named {key}.");

		// Passed explicitly, never set on the thread, so the API, realtime hub and staff pages keep the invariant culture.
		public static CultureInfo CultureOf(HttpRequest request)
		{
			return English;
		}
	}
}
