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

using System.Net;

namespace GenOnlineService.Identity
{

	// Pages need no script: the language and account menus are <details>.
	public static class PortalLook
	{

		private static string E(string? value) => WebUtility.HtmlEncode(value ?? String.Empty);

		public const string LanguagePath = "/users/language";

		public static string Way(string href, string text) => $"<div class=\"gp-actions\"><a href=\"{E(href)}\" class=\"gp-btn gp-btn-outline gp-btn-fill\">{E(text)}</a></div>";
	}
}
