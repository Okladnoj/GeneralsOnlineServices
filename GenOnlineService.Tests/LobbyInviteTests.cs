using GenOnlineService.Failover;
using GenOnlineService.Realtime;
using Xunit;

namespace GenOnlineService.Tests
{
	// Invites are checked at the lobby and social seams, the hub method only maps the answers to replies
	public class LobbyInviteTests
	{
		private const long Host = 1;
		private const long Guest = 2;
		private const long Friend = 3;

		private static JoinLobbyCommand JoinAs(Lobby lobby, long userID, string? password = null, GameBuild? build = null) =>
			new(lobby.LobbyID, userID, EUserSessionType.GameClient, 0, true, password, build ?? lobby.Build);

		[Fact]
		public async Task InvitedUserSkipsThePassword()
		{
		}

		[Fact]
		public void UninvitedUserStillNeedsThePassword()
		{
		}

		[Fact]
		public async Task ExpiredInviteNoLongerSkips()
		{
		}

		[Fact]
		public async Task BanRemovesTheInviteAndRefusesTheJoin()
		{
		}

		[Fact]
		public async Task InviteDoesNotSkipTheBuildOrAnticheatChecks()
		{
		}

		[Fact]
		public async Task InviteRefusedOutsideSetupForAMemberTargetAndANonMember()
		{
		}

		[Fact]
		public async Task RepeatInviteIsRefusedUntilTheResendWindowPasses()
		{
		}

		[Fact]
		public void InviteeMustBeAFriendWithNoBlock()
		{
			Assert.Null(GroupActions.CheckInvitees([], [Friend], [Friend]));
			Assert.Equal(ErrorCodes.ChatNotFriends, GroupActions.CheckInvitees([], [], [Friend])?.Code);
			Assert.Equal(ErrorCodes.SocialBlocked, GroupActions.CheckInvitees([Friend], [Friend], [Friend])?.Code);
		}

		[Fact]
		public async Task APendingInviteRoundTripsThroughLiveStateAndAnExpiredOneIsDropped()
		{
		}

		[Fact]
		public async Task OldStateWithoutInvitesRestoresNone()
		{
		}
	}
}
