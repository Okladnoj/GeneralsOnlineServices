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

namespace GenOnlineService.Realtime
{

	// The cached social sets of the users online on one copy and of the lobby hosts it keeps, kept current by the social changes of every copy
	internal sealed class BlockCaches
	{
		private long m_sequence;

		public BlockCaches(Func<long, UserSocialContainer?> of)
		{
		}

		// Counts every change this copy applied, a read of the database that saw it move reads again
		public long Sequence => Interlocked.Read(ref m_sequence);

		// Marks a change of a cached set made outside Apply, so a database read that raced it reads again
		public void Touch() => Interlocked.Increment(ref m_sequence);

		// Replaces the user's cached blocks, friends and incoming requests with the stored ones, so the last change any copy made wins whatever order the messages took
		public async Task ReloadAsync(IDbContextFactory<AppDbContext> dbFactory, long userID)
		{
		}

		public static async Task<UserSocialContainer> ReadAsync(AppDbContext db, long userID) => new UserSocialContainer
		{
			Blocked = (await db.Blocks.AsNoTracking().Where(b => b.UserId == userID).Select(b => b.BlockedUserId).ToListAsync()).ToHashSet(),
			Friends = (await db.Friendships.AsNoTracking().Where(f => f.UserIdLow == userID || f.UserIdHigh == userID)
				.Select(f => f.UserIdLow == userID ? f.UserIdHigh : f.UserIdLow).ToListAsync()).ToHashSet(),
			PendingRequests = (await db.FriendRequests.AsNoTracking().Where(r => r.ToUserId == userID).Select(r => r.FromUserId).ToListAsync()).ToHashSet()
		};
	}

	// Block decisions that stay current across copies: cached lists for the lobby list and matchmaking pairing, the database for joins and formed matches
	public static class RealtimeBlocks
	{

		internal static BlockCaches Local { get; } = new BlockCaches(userID => SocialState.Of(userID) ?? LobbyHosts.Of(userID));

		private static IDbContextFactory<AppDbContext> DbFactory => ServiceLocator.Services.GetRequiredService<IDbContextFactory<AppDbContext>>();

		// with the Redis backplane every copy reads both users' sets again
		public static async Task SocialChangedAsync(long userID, long otherID)
		{
		}

		public static async Task ChangedAsync(long userID, long otherID, bool blocked)
		{
		}

		// Nothing to read before the service started, as in tests
		public static Task ReloadAsync(long userID) => ServiceLocator.Services == null ? Task.CompletedTask : Local.ReloadAsync(DbFactory, userID);

		// A cached answer the database contradicts was missed or raced, the reload makes the cache agree again
		public static void Resync(long userID)
		{
			RealtimeOut.Fire(ReloadAsync(userID));
		}
	}
}
