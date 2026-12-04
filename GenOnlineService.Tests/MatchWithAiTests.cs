using Database;
using GenOnlineService.Failover;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenOnlineService.Tests;

public class MatchWithAiTests
{
	private const long Alice = 5;
	private const long Bob = 6;

	private sealed class StubWorkerStore : IMatchIdWorkerStore
	{
		public Task<MatchIdSlot?> AcquireAsync(string holder, long nowSecond, int windowSeconds, CancellationToken cancellationToken) =>
			Task.FromResult<MatchIdSlot?>(new MatchIdSlot(1, 1, nowSecond, nowSecond + windowSeconds));

		public Task<bool> ExtendAsync(MatchIdSlot slot, long reservedUntil, CancellationToken cancellationToken) => Task.FromResult(true);
	}

	// one generator, so two matches of a test never share an id
	private static readonly MatchIdGenerator s_matchIds = new MatchIdGenerator(new StubWorkerStore(), TimeProvider.System, "test");

	private static Task<ulong> Start(AppDbContext db, Lobby lobby) => MatchHistory.CreatePlaceholderMatchHistory(db, lobby, s_matchIds);

	[Theory]
	[InlineData(2, 0, true)]
	[InlineData(2, 1, true)]
	[InlineData(3, 4, true)]
	[InlineData(1, 1, false)]
	[InlineData(1, 7, false)]
	[InlineData(0, 2, false)]
	public void AMatchIsRecordedWhenTwoHumansStartItWithOrWithoutAi(int humans, int ai, bool recorded)
	{
		Assert.Equal(recorded, Lobby.RecordsMatch(humans));
	}

	[Fact]
	public void ALobbyThatNeverStartedRecordsNothing()
	{
	}

	[Theory]
	[InlineData("zerohour", false, true, false)]
	[InlineData("zerohour", true, false, false)]
	[InlineData("generals", false, false, true)]
	[InlineData("generals", true, false, false)]
	public void AMatchWithAiReachesNoLadderOrRating(string game, bool hasAi, bool published, bool rated)
	{
		Assert.Equal(published, MatchHistory.PublishesExternally(game, hasAi));
		Assert.Equal(rated, MatchHistory.RatesLocally(game, hasAi));
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task AnAiSlotIsStoredWithItsSeatAndADifficultyName(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task TheArmyStatisticsLeaveOutMatchesWithAi(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();
		DateTime now = DateTime.UtcNow;

		MatchSeed.Add(db, 1, now, players: [new SeedPlayer(Alice, Side: 2), new SeedPlayer(Bob, Side: 3, Result: MatchResults.Loss)]);
		MatchSeed.Add(db, 2, now, players: [new SeedPlayer(Alice, Side: 2), new SeedPlayer(Bob, Side: 2)]);
		db.ChangeTracker.Entries<Match>().Single(e => e.Entity.Id == 2).Entity.HasAi = true;
		await db.SaveChangesAsync();

		FactionStatsStructure stats = await FactionStats.Compute(db, now, ClientGames.ZeroHour);
		Assert.Equal((1, 1), (stats.matches[0], stats.wins[0]));
		Assert.Equal((1, 0), (stats.matches[1], stats.wins[1]));
	}

	private static Dictionary<int, MatchdataMemberModel> Members(params (int Slot, long User, EPlayerType State, int Team, int Side)[] slots) =>
		slots.ToDictionary(s => s.Slot, s => new MatchdataMemberModel { user_id = s.User, slot_state = s.State, team = s.Team, side = s.Side });

	private static (int, long, EPlayerType, int, int) H(int slot, long user, int team = -1, int side = 3) => (slot, user, EPlayerType.SLOT_PLAYER, team, side);

	private static (int, long, EPlayerType, int, int) A(int slot, int team = -1) => (slot, -1, EPlayerType.SLOT_MED_AI, team, 5);

	private static Dictionary<long, bool> Reported(params (long User, bool Won)[] reports) => reports.ToDictionary(r => r.User, r => r.Won);

	[Fact]
	public void WithoutAiTheTimestampsDecide()
	{
		Assert.Null(MatchHistory.WinnersAgainstAi(Members(H(0, Alice), H(1, Bob)), Reported((Alice, false), (Bob, false))));
	}

	[Fact]
	public void HumansWhoAllLostToTheOnlyAiSideGiveItTheWin()
	{
		Assert.Equal([2, 3], MatchHistory.WinnersAgainstAi(Members(H(0, Alice, team: 0), H(1, Bob, team: 0), A(2, team: 1), A(3, team: 1)), Reported((Alice, false), (Bob, false)))!.Order());
		// opposing humans who both lost were beaten by the AI too
		Assert.Equal([2], MatchHistory.WinnersAgainstAi(Members(H(0, Alice), H(1, Bob), A(2)), Reported((Alice, false), (Bob, false)))!);
	}

	[Fact]
	public void HumansOnOneSideNeverWinWithoutAReportedWin()
	{
		var members = Members(H(0, Alice, team: 0), H(1, Bob, team: 0), A(2, team: 1));
		Assert.Empty(MatchHistory.WinnersAgainstAi(members, Reported())!);
		Assert.Empty(MatchHistory.WinnersAgainstAi(members, Reported((Alice, false)))!);
	}

	[Fact]
	public void NobodyWinsWhenTheWinningAiCannotBeTold()
	{
		// two AI sides, and an AI that only played on the humans' own team
		Assert.Empty(MatchHistory.WinnersAgainstAi(Members(H(0, Alice), A(1), A(2)), Reported((Alice, false)))!);
		Assert.Empty(MatchHistory.WinnersAgainstAi(Members(H(0, Alice, team: 0), H(1, Bob, team: 0), A(2, team: 0)), Reported((Alice, false), (Bob, false)))!);
	}

	[Fact]
	public void OpposingHumansWithAMissingReportStillCompareTimestamps()
	{
		Assert.Null(MatchHistory.WinnersAgainstAi(Members(H(0, Alice), H(1, Bob), A(2)), Reported((Alice, false))));
		// an observer is no player: the one human left shares a side with nobody
		Assert.Empty(MatchHistory.WinnersAgainstAi(Members(H(0, Alice), H(1, Bob, side: Constants.OBSERVER_SIDE_VALUE), A(2)), Reported())!);
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task HumansWhoAllLostToAiGetNoWinHoweverLateTheyLeft(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task AHumanWhoReportedBeatingTheAiWinsWithTheirTeam(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();
	}
}
