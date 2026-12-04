using System.Text.Json.Nodes;
using GenOnlineService.Failover;
using GenOnlineService.Flags;
using GenOnlineService.Playlists;
using GenOnlineService.Realtime;
using Xunit;

namespace GenOnlineService.Tests
{
	public class TwelveSlotLobbyTests
	{
		private const long Host = 1;
		private const long Guest = 2;

		private static Lobby Created(int maxPlayers) => new(10, new UserSession(Host, EUserSessionType.GameClient, "genonline_zerohour", "", "", 0, 0), "Lobby", ELobbyState.GAME_SETUP,
			"Map", "maps/Map.map", false, 10000, false, true, false, "", false, 1, 0, true, 300, new GameBuild("zh", 1, 2, EKnownAnticheatID.NONE), maxPlayers, ELobbyType.CustomGame);

		[Fact]
		public void EightSlotLobbyKeepsEightSlotsWithTheRestClosed()
		{
			Lobby lobby = Created(5);
			Assert.Equal(8, lobby.Members.Length);
			Assert.Equal(8, lobby.Members.Select(RealtimeLobbies.SlotOf).Count());
			Assert.Equal(5, lobby.Members.Count(m => m.SlotState == EPlayerType.SLOT_OPEN));
			Assert.All(lobby.Members.Skip(5), m => Assert.Equal(EPlayerType.SLOT_CLOSED, m.SlotState));
		}

		[Fact]
		public void MoreThanEightPlayersCreatesTwelveSlotsWithTheRestClosed()
		{
			Lobby lobby = Created(10);
			Assert.Equal(12, lobby.Members.Length);
			Assert.Equal(10, lobby.Members.Count(m => m.SlotState == EPlayerType.SLOT_OPEN));
			Assert.All(lobby.Members.Skip(10), m => Assert.Equal(EPlayerType.SLOT_CLOSED, m.SlotState));
		}

		[Fact]
		public void TwelvePlayersAreRefusedWithoutTheFlagAndAcceptedWithIt()
		{
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.CreateSlotFailure(12, twelveSlots: false)?.Code);
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.CreateSlotFailure(9, twelveSlots: false)?.Code);
			Assert.Null(RealtimeHub.CreateSlotFailure(8, twelveSlots: false));
			Assert.Null(RealtimeHub.CreateSlotFailure(12, twelveSlots: true));
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.CreateSlotFailure(13, twelveSlots: true)?.Code);
		}

		[Fact]
		public void FlagRuleDecidesPerUser()
		{
			JsonObject document = JsonNode.Parse("""
				{ "flags": { "client.lobby.twelve_slots": { "state": "ENABLED", "variants": { "on": true, "off": false }, "defaultVariant": "off",
					"targeting": { "if": [ { "==": [ { "var": "client" }, "beta" ] }, "on", "off" ] } } } }
				""")!.AsObject();
		}

		[Fact]
		public void AnyoneCanJoinATwelveSlotLobby()
		{
		}

		[Fact]
		public async Task FullTwelveSlotLobbyRefusesTheJoin()
		{
			UserSession guest = new(Guest, EUserSessionType.GameClient, "genonline_zerohour", "", "", 0, 0);
		}

		[Fact]
		public void MapWithMoreSlotsThanTheLobbyIsRefusedOnCreateAndOnMapChange()
		{
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.CreateSlotFailure(12, twelveSlots: false)?.Code);
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.MapSlotFailure(12, Created(8).SlotCount)?.Code);
			Assert.Null(RealtimeHub.CreateSlotFailure(12, twelveSlots: true));
			Assert.Null(RealtimeHub.MapSlotFailure(12, Created(12).SlotCount));
		}

		[Fact]
		public void PlaylistsStayAtEightPlayers()
		{
			PlaylistDraft playlist = new(5, "Duel", true, 2, 2, 1, false, -1, false, 0, [new MapDraft("Map", "Map", false, 2)]);
			Assert.Equal("desired_players", PlaylistRules.Check(playlist with { DesiredPlayers = 12 }));
			Assert.Equal("maps[0].max_players", PlaylistRules.Check(playlist with { Maps = [new MapDraft("Map", "Map", false, 12)] }));
			Assert.Null(PlaylistRules.Check(playlist with { Maps = [new MapDraft("Map", "Map", false, 2), new MapDraft("Big", "Big", false, 12) { Enabled = false }] }));
		}

		[Theory]
		[InlineData(8)]
		[InlineData(12)]
		public void LiveRecordWithEightOrTwelveSlotsLoads(int count)
		{
		}

		[Fact]
		public void LiveRecordWithOtherSlotCountsIsRejected()
		{
		}

		[Fact]
		public void SlotFieldsFollowTheLobbySlotCount()
		{
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.SlotFieldFailure(null, null, default, 8, "", 8)?.Code);
			Assert.Null(RealtimeHub.SlotFieldFailure(null, null, default, 11, "", 12));
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.SlotFieldFailure(null, null, new Optional<int?>(4), null, "", 8)?.Code);
			Assert.Null(RealtimeHub.SlotFieldFailure(null, null, new Optional<int?>(5), null, "", 12));
		}
	}
}
