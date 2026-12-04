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

namespace GenOnlineService.Investigation
{
	public static class MacAddresses
	{

		public static string? DigitsOf(string? text)
		{
			if (String.IsNullOrWhiteSpace(text))
			{
				return null;
			}

			string value = text.Trim().ToUpperInvariant();

			var digits = new System.Text.StringBuilder(12);
			foreach (char c in value)
			{
				if (c is ':' or '-' or '.' or ' ')
				{
					continue;
				}
				if (!Uri.IsHexDigit(c))
				{
					return null;
				}
				digits.Append(c);
			}
			return digits.Length == 12 ? digits.ToString() : null;
		}

		// The U/L bit of the first octet: virtual adapters and randomized addresses set it, vendors never assign it
		public static bool IsLocallyAdministered(string digits) => (Int32.Parse(digits.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) & 0x02) != 0;
	}

	public sealed class OuiRegistry
	{

		public string? VendorOf(string? macAddress)
		{
			string? digits = MacAddresses.DigitsOf(macAddress);
			if (digits == null)
			{
				return null;
			}
			return null;
		}
	}
}
