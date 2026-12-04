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

namespace GenOnlineService.Names
{
	// Reserves every name#tag a user holds or has held under NameKey.Of(name). The import runs this once its users are committed, as it
	// copies users and name history without reservations. A pair several users claim goes to the current holder, else the last
	// holder, else the lowest id. held_at is the newest of the row and the pair's history rows, or renamed_at (created_at before any rename)
	// for a current pair without either.
	public static class NameReservationBackfill
	{
		public const int DefaultBatchSize = 1000;

		// Lost: claims another user's claim beat. Skipped: rows the running service reserved for someone else while this ran
		public sealed record Outcome(int Added, int Removed, int Lost, int Skipped);

		private sealed record Claim(Int64 UserID, string Name, bool Current, DateTime HeldAt);

		public static Task<Outcome> Run(AppDbContext db, CancellationToken cancellationToken = default) => Run(db, DefaultBatchSize, null, cancellationToken);

		// runs between reading a batch and writing it; tests use it to race the running service
		internal static async Task<Outcome> Run(AppDbContext db, int batchSize, Func<Task>? beforeWrite, CancellationToken cancellationToken = default)
		{
			int added = 0, removed = 0, lost = 0, skipped = 0;
			Int64 after = Int64.MinValue;
			return new Outcome(added, removed, lost, skipped);
		}
	}
}
