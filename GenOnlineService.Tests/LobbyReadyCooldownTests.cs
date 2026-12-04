using GenOnlineService.Failover;
using Xunit;

namespace GenOnlineService.Tests
{
	public class LobbyReadyCooldownTests
	{
		private static readonly DateTimeOffset T0 = DateTimeOffset.UnixEpoch;

		private static Lobby NewLobby() => Lobby.FromLive(new LobbyLive
		{
			Id = 10,
			Owner = 1,
			Name = "lobby",
			State = (int)ELobbyState.GAME_SETUP,
			Type = (int)ELobbyType.CustomGame,
			Slots = Enumerable.Range(0, Lobby.DefaultSlotCount).Select(index => new LobbyMemberLive
			{
				SlotIndex = index,
				SlotState = (int)(index <= 1 ? EPlayerType.SLOT_PLAYER : EPlayerType.SLOT_OPEN),
				UserId = index <= 1 ? index + 1 : -1
			}).ToList()
		});

		[Fact]
		public void ToggleWithinThreeSecondsIsRefusedAndAllowedAfter()
		{
			LobbyMember member = NewLobby().GetMemberFromUserID(2)!;
			Assert.True(member.TryChangeReady(true, T0, out _));
			Assert.False(member.TryChangeReady(false, T0.AddMilliseconds(1000), out long retry));
			Assert.Equal(2000, retry);
			Assert.True(member.IsReady);
			Assert.True(member.TryChangeReady(false, T0.AddMilliseconds(3000), out _));
			Assert.False(member.IsReady);
		}

		[Fact]
		public void SameValueIsANoOpSuccessThatNeitherStartsNorChecksTheCooldown()
		{
			LobbyMember member = NewLobby().GetMemberFromUserID(2)!;
			Assert.True(member.TryChangeReady(false, T0, out _));
			Assert.True(member.TryChangeReady(true, T0, out _));
			Assert.True(member.TryChangeReady(true, T0.AddMilliseconds(100), out _));
			Assert.False(member.TryChangeReady(false, T0.AddMilliseconds(2900), out _));
		}

		[Fact]
		public void ResetReadyStatesDoesNotStartTheCooldown()
		{
			Lobby lobby = NewLobby();
			LobbyMember member = lobby.GetMemberFromUserID(2)!;
			member.SetReadyState(true);
			lobby.ResetReadyStates();
			Assert.True(member.TryChangeReady(true, T0, out _));
		}
	}
}
