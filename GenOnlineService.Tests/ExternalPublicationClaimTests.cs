using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenOnlineService.Tests;

public class ExternalPublicationClaimTests
{
	private static readonly DateTime Now = new(2026, 12, 3, 22, 0, 0, DateTimeKind.Utc);

	// Two service instances read the same pending match, only the first claim wins, and an expired claim can be taken again
	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task OnlyOneInstanceClaimsAPendingMatch(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using (AppDbContext db = probe.Open())
		{
			db.Matches.Add(new Match { Id = 77, Name = "claim", MapName = "map" });
			db.MatchPublications.Add(new MatchPublication { MatchId = 77, NextAttemptAt = Now, Attempts = 0 });
			await db.SaveChangesAsync();
		}

		Database.ExternalPublicationWorkItem item = new(77, 1);
		TimeSpan lease = TimeSpan.FromMinutes(5);
		await using (AppDbContext a = probe.Open())
		await using (AppDbContext b = probe.Open())
		{
			Assert.True(await Database.MatchHistory.ClaimExternalPublication(a, item, Now, lease, CancellationToken.None));
			Assert.False(await Database.MatchHistory.ClaimExternalPublication(b, item, Now, lease, CancellationToken.None));
		}

		await using (AppDbContext db = probe.Open())
		{
			MatchPublication row = await db.MatchPublications.AsNoTracking().SingleAsync(p => p.MatchId == 77);
			Assert.Equal(1, row.Attempts);
			Assert.Equal(Now + lease, row.NextAttemptAt);
			Assert.Null(row.PublishedAt);

			Database.ExternalPublicationWorkItem retry = new(77, 2);
			Assert.False(await Database.MatchHistory.ClaimExternalPublication(db, retry, Now, lease, CancellationToken.None));
			Assert.True(await Database.MatchHistory.ClaimExternalPublication(db, retry, Now + lease, lease, CancellationToken.None));
		}
	}
}
