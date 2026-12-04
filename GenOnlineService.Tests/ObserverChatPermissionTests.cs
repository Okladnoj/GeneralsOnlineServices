using System.Text.Json;
using GenOnlineService.Failover;
using GenOnlineService.Realtime;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace GenOnlineService.Tests;

public class ObserverChatPermissionTests
{
	[Fact]
	public void TheCasterHoldsThePermissionYetStaysNonStaffWithoutRank()
	{
		RoleCatalog catalog = RoleCatalog.Defaults;

		Assert.Contains(Permissions.ChatObserverEveryone, catalog.Roles[RoleCatalog.Caster].Permissions);
		Assert.False(catalog.IsStaff(RoleCatalog.Caster));
		Assert.Equal(0, catalog.RankOf([RoleCatalog.Caster]));
	}

	[Fact]
	public void TheModeratorKeepsItsRankAndStaffStatus()
	{
		RoleCatalog catalog = RoleCatalog.Defaults;

		Assert.Contains(Permissions.ChatObserverEveryone, catalog.Roles[RoleCatalog.Moderator].Permissions);
		Assert.True(catalog.IsStaff(RoleCatalog.Moderator));
		Assert.Equal(RoleCatalog.ModeratorPosition, catalog.RankOf([RoleCatalog.Moderator]));
	}

	[Fact]
	public void ThePermissionAloneConfersNoStaffButAnotherPermissionStillDoes()
	{
		Assert.False(Permissions.AnyStaff([Permissions.ChatObserverEveryone, Permissions.LocalApiMatch]));
		Assert.True(Permissions.AnyStaff([Permissions.ChatObserverEveryone, Permissions.ChatDeleteAny]));
	}

	// the probe tests load the role cache from databases where low user ids hold staff roles
	private const long NonHolder = 9_000_000_001;

	private static Lobby NewLobby() => Lobby.FromLive(new LobbyLive
	{
		Id = 10,
		Owner = NonHolder,
		Name = "lobby",
		State = (int)ELobbyState.GAME_SETUP,
		Type = (int)ELobbyType.CustomGame,
		Slots = Enumerable.Range(0, Lobby.DefaultSlotCount).Select(index => new LobbyMemberLive
		{
			SlotIndex = index,
			SlotState = (int)(index == 0 ? EPlayerType.SLOT_PLAYER : EPlayerType.SLOT_OPEN),
			UserId = index == 0 ? NonHolder : -1
		}).ToList()
	});

	[Fact]
	public void ASlotOfANonHolderOmitsTheField()
	{
		string json = JsonSerializer.Serialize(RealtimeLobbies.SlotOf(NewLobby().GetMemberFromUserID(NonHolder)!), RealtimeJson.Create());

		Assert.DoesNotContain("observer_chat_everyone", json);
	}

	[Fact]
	public void ASlotFlaggedForAHolderCarriesTrue()
	{
		string json = JsonSerializer.Serialize(new Slot { ObserverChatEveryone = true }, RealtimeJson.Create());

		Assert.Contains("\"observer_chat_everyone\":true", json);
	}
}
