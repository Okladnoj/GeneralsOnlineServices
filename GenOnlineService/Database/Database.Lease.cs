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

using Microsoft.EntityFrameworkCore;

// EF1002/EF1003: the interpolated parts are fixed SQL (now(), the row id, parameter placeholders); every value is a parameter
#pragma warning disable EF1002, EF1003
namespace Database
{
	// Lease statements that compare with the database clock, never a copy's clock, each change is one conditional UPDATE.
	// PostgreSQL only: more than one service copy is supported there alone, the table also exists in the MySQL model but stays unused.
	public static class Lease
	{
		public const int RowID = 1;
	}
}
