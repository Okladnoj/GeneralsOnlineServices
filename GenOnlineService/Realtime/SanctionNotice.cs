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

namespace GenOnlineService.Realtime
{
	public enum SanctionPlaceKind { }

	public readonly record struct SanctionPlace(SanctionPlaceKind Kind, long ID)
	{
		// Kept in the audit details of the sanction
		public override string ToString() => $"{Kind.ToString().ToLowerInvariant()}:{ID.ToString(CultureInfo.InvariantCulture)}";
	}

	// The public line a kick, mute or ban leaves where the staff member took it
	public static class SanctionNotice
	{
	}
}
