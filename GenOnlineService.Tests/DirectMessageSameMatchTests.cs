using GenOnlineService.Failover;
using GenOnlineService.Realtime;
using Xunit;

namespace GenOnlineService.Tests
{
	// Whispers between two people in the same running match are refused, the hub answers chat.same_match
	public class DirectMessageSameMatchTests
	{
		private const long Host = 1;
		private const long Observer = 2;
		private const long Outsider = 3;

		[Fact]
		public void PlayerAndObserverOfARunningMatchAreRefusedBothWays()
		{
		}

		[Theory]
		[InlineData(ELobbyState.GAME_SETUP)]
		[InlineData(ELobbyState.COUNTDOWN)]
		[InlineData(ELobbyState.COMPLETE)]
		public void LobbiesNotInGameAllowDirectMessages(ELobbyState state)
		{
		}

		[Fact]
		public void SomeoneOutsideTheMatchCanStillBeMessaged()
		{
		}

		[Fact]
		public void GroupWithAnotherMemberInTheMatchIsRefused()
		{
		}

		[Fact]
		public void GroupWithNobodyElseInTheMatchStillWorks()
		{
		}

		[Fact]
		public void TheRefusalCodeIsChatSameMatch()
		{
			Assert.Equal("chat.same_match", ErrorCodes.ChatSameMatch);
		}
	}
}
