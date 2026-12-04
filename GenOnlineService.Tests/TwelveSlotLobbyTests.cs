using GenOnlineService.Failover;
using GenOnlineService.Playlists;
using GenOnlineService.Realtime;
using GenOnlineService.Rest;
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

		// a player role granted only the twelve slot permission, as staff would set it up in the role editor
		private static readonly RoleCatalog s_catalog = RoleCatalog.From(RoleCatalog.BuiltInDefinitions.Append(
			new RoleDefinition("host", "Host", null, null, 1500, false, new HashSet<string>([Permissions.LobbyTwelveSlots], StringComparer.Ordinal))));

		private static readonly IReadOnlyCollection<string> s_holder = s_catalog.PermissionsFor(["host"]);
		private static readonly IReadOnlyCollection<string> s_player = s_catalog.EveryoneRole.Permissions;

		[Fact]
		public void TwelvePlayersAreRefusedWithoutThePermissionAndAcceptedWithIt()
		{
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.CreateSlotFailure(12, s_player)?.Code);
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.CreateSlotFailure(9, s_player)?.Code);
			Assert.Null(RealtimeHub.CreateSlotFailure(12, s_holder));
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.CreateSlotFailure(13, s_holder)?.Code);
		}

		[Theory]
		[InlineData(1)]
		[InlineData(8)]
		public void EightSlotCreationNeedsNoPermission(int maxPlayers)
		{
			Assert.Null(RealtimeHub.CreateSlotFailure(maxPlayers, s_player));
			Assert.Null(RealtimeHub.CreateSlotFailure(maxPlayers, s_holder));
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.CreateSlotFailure(0, s_player)?.Code);
		}

		[Fact]
		public void TheTwelveSlotPermissionIsGrantableToPlayersWithoutMakingThemStaff()
		{
			Assert.Contains(Permissions.LobbyTwelveSlots, Permissions.Human);
			Assert.Contains(PermissionCatalog.Entries, e => e.Name == Permissions.LobbyTwelveSlots);
			Assert.False(s_catalog.IsStaff("host"));
			Assert.Equal(0, s_catalog.RankOf(["host"]));
			Assert.True(Permissions.AnyStaff([Permissions.LobbyTwelveSlots, Permissions.ModerationKick]));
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
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.CreateSlotFailure(12, s_player)?.Code);
			Assert.Equal(ErrorCodes.InvalidArgument, RealtimeHub.MapSlotFailure(12, Created(8).SlotCount)?.Code);
			Assert.Null(RealtimeHub.CreateSlotFailure(12, s_holder));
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
