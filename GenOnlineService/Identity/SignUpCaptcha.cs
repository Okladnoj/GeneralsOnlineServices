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

using System.Text.RegularExpressions;
using System.Threading.RateLimiting;

namespace GenOnlineService.Identity
{
	// Cloudflare Turnstile on sign-up, off until both keys are configured
	public sealed class SignUpCaptcha
	{
		public const string HttpClientName = "turnstile";
		public const string TokenField = "cf-turnstile-response";
		public const string ScriptUrl = "https://challenges.cloudflare.com/turnstile/v0/api.js";
		// The page sets no script policy otherwise, so the widget needs its host named once one exists
		public const string ContentSecurityPolicy = "frame-ancestors 'none'; script-src 'self' https://challenges.cloudflare.com; frame-src https://challenges.cloudflare.com";
		private readonly CaptchaSettings m_settings;

		public bool Enabled => m_settings.Enabled;

		public string Widget() => $"<div class=\"cf-turnstile\" data-sitekey=\"{System.Net.WebUtility.HtmlEncode(m_settings.TurnstileSiteKey)}\"></div><script src=\"{ScriptUrl}\" async defer></script>";
	}

	// FingerprintJS visitor ids are 32 hex characters, a weak signal that must never reach the database unchecked
	public static class BrowserFingerprints
	{
		public const string Field = "fp_visitor_id";
		public const string LibraryPath = "/portal/fp.umd.min.js";
		public const string LoaderPath = "/portal/browser-fingerprint.js";

		private static readonly Regex s_valid = new("^[0-9a-fA-F]{16,64}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

		public static string? Clean(string? visitorId)
			=> visitorId != null && s_valid.IsMatch(visitorId) ? visitorId.ToLowerInvariant() : null;

		// Both files are served by this host, so the page works without a CDN and without a script policy change
		public static string Markup()
			=> $"<input type=\"hidden\" name=\"{Field}\" id=\"{Field}\"><script src=\"{PortalAssets.Url(LibraryPath)}\" defer></script><script src=\"{PortalAssets.Url(LoaderPath)}\" defer></script>";
	}
}
