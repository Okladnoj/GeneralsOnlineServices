using Xunit;

namespace GenOnlineService.Tests;

public class ExternalPlayerRatingTests
{
	// Answer of strata.gamereplays.org/api/players/90?league_id=2, 2026-12-03
	private const string WithLeague = """{"data":{"90":{"overall":{"rating":1000,"matches":0},"season":{"rating":1000,"matches":0},"stats":{"matches":0,"wins":0,"losses":0,"win_rate":0,"current_streak":0,"best_win_streak":0}}}}""";
	// Answer of strata.gamereplays.org/api/players/90 without a league
	private const string WithoutLeague = """{"data":{"90":{"stats":{"matches":0,"wins":0,"losses":0,"win_rate":0,"current_streak":0,"best_win_streak":0}}}}""";

	[Fact]
	public void ReadsTheRatingsOfThePlayerEndpoint()
	{
		EloData? elo = ExternalLeaderboardsClient.ReadPlayerRating(WithLeague.Replace("\"rating\":1000,\"matches\":0},\"season\"", "\"rating\":1234,\"matches\":7},\"season\""), 90);
		Assert.NotNull(elo);
		Assert.Equal(1234, elo.Rating);
		Assert.Equal(1000, elo.MonthlyRating);
		Assert.Equal(7, elo.NumMatches);
	}

	[Fact]
	public void AnAnswerWithoutTheLeagueOrThePlayerHasNoRating()
	{
		Assert.Null(ExternalLeaderboardsClient.ReadPlayerRating(WithoutLeague, 90));
		Assert.Null(ExternalLeaderboardsClient.ReadPlayerRating(WithLeague, 91));
	}

	// The old path answered the same shape without stats, so the parser still reads it
	[Fact]
	public void ReadsTheOldRatingAnswer()
	{
		EloData? elo = ExternalLeaderboardsClient.ReadPlayerRating("""{"data":{"90":{"overall":{"rating":1000,"matches":0},"season":{"rating":1000,"matches":0}}}}""", 90);
		Assert.NotNull(elo);
		Assert.Equal(1000, elo.Rating);
	}
}
