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


namespace GenOnlineService.Mail
{
	// MJML body inside Templates/layout.mjml plus a plain-text twin, embedded and compiled once by Mjml.Net (no Node.js in the build).
	// {{name}} placeholders are filled after compiling: HTML-encoded in the HTML part, as written in the text part. A placeholder without
	// a value is an error, never a gap in a sent mail.
	// Mails go out in the player's language (AccountsText.Supported): layout, body and text from that language's copies
	// (layout.de.mjml, confirmation.de.mjml, confirmation.de.txt), each falling back to English when a language has none.
	public static partial class EmailTemplates
	{
		public const string Confirmation = "confirmation";
		public const string PasswordReset = "password_reset";
	}
}
