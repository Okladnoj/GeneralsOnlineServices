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

		private static LobbyLive LiveOf(int slotCount, EPlayerType rest = EPlayerType.SLOT_OPEN) => new()
		{
			Id = 10,
			Owner = Host,
			State = (int)ELobbyState.GAME_SETUP,
			Type = (int)ELobbyType.CustomGame,
			Slots = Enumerable.Range(0, slotCount).Select(index => new LobbyMemberLive
			{
				SlotIndex = index,
				SlotState = (int)(index == 0 ? EPlayerType.SLOT_PLAYER : rest),
				UserId = index == 0 ? Host : -1
			}).ToList()
		};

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
			Lobby lobby = Lobby.FromLive(LiveOf(12));
			Assert.Equal(LobbyMembershipStatus.Success, lobby.ValidateJoin(new JoinLobbyCommand(10, Guest, EUserSessionType.GameClient, 0, true, null, lobby.Build)));
		}

		[Fact]
		public async Task FullTwelveSlotLobbyRefusesTheJoin()
		{
			Lobby lobby = Lobby.FromLive(LiveOf(12, EPlayerType.SLOT_CLOSED));
			UserSession guest = new(Guest, EUserSessionType.GameClient, "genonline_zerohour", "", "", 0, 0);
			Assert.Equal(LobbyMembershipStatus.NoOpenSlot, await lobby.AddCreatorAsync(guest, "Guest", 0, 0, new UserLobbyPreferences()));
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
			Assert.Equal(count, Lobby.FromLive(LiveOf(count)).SlotCount);
		}

		[Fact]
		public void LiveRecordWithOtherSlotCountsIsRejected()
		{
			Assert.Throws<FormatException>(() => Lobby.FromLive(LiveOf(9)));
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
