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


namespace GenOnlineService.Names
{
	// The character profile that player names and clan tags share. Every character is a letter or digit that UTS #39 marks Allowed in identifiers, in the
	// Basic Multilingual Plane, in NFC and no combining mark, because the game draws one UTF-16 unit per glyph cell. A name or tag has one script, and Latin
	// may mix with one other allowed script. Names also take inner single spaces and - _ . ' [ ] ( ) { }, and never @ : #.
	public static class NameProfile
	{
	}
}
