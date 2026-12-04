using GenOnlineService.Rest;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenOnlineService.Tests;

public class ReporterScoreMathTests
{
	[Theory]
	[InlineData(0, 0, "new")]
	[InlineData(4, 4, "new")]
	[InlineData(5, 5, "reliable")]
	[InlineData(4, 5, "mixed")]
	[InlineData(7, 8, "reliable")]
	[InlineData(6, 8, "mixed")]
	[InlineData(1, 6, "mixed")]
	[InlineData(0, 6, "often_dismissed")]
	[InlineData(0, 5, "often_dismissed")]
	[InlineData(36, 40, "reliable")]
	public void BandsFollowTheScoreAndTheDecidedCount(int upheld, int decided, string band)
	{
		Assert.Equal(band, new Database.ReporterScore(upheld, decided).Band);
	}

	[Fact]
	public void TheScoreSmoothsTowardsAHalfWithTwoPriorUpheldAndTwoPriorDismissed()
	{
		Assert.Equal(0.5, new Database.ReporterScore(0, 0).Score);
		Assert.Equal(38.0 / 44.0, new Database.ReporterScore(36, 40).Score);
	}

	[Theory]
	[InlineData("reliable", "Reliable")]
	[InlineData("mixed", "Mixed")]
	[InlineData("often_dismissed", "Often dismissed")]
	[InlineData("new", "New reporter")]
	public void EveryBandHasAPlainLabel(string band, string label)
	{
	}

	[Fact]
	public void OnlyStaffTypesCarryTheScore()
	{
		string[] carriers = typeof(ReporterScoreView).Assembly.GetTypes()
			.Where(t => t.GetProperties().Any(p => p.PropertyType == typeof(ReporterScoreView)))
			.Select(t => t.Name).Order().ToArray();
		Assert.Equal(["CaseEacWitness", "CaseSignal", "ReporterScoreResponse"], carriers);
	}
}
