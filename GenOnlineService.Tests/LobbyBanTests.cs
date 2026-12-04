using System.Text.Json;
using GenOnlineService.Failover;
using GenOnlineService.Realtime;
using Xunit;

namespace GenOnlineService.Tests
{
	// The hub method only maps these statuses to replies, so the lobby level seam is tested
	public class LobbyBanTests
	{
		private const long Host = 1;
		private const long Guest = 2;

		private static JoinLobbyCommand JoinAs(Lobby lobby, long userID) =>
			new(lobby.LobbyID, userID, EUserSessionType.GameClient, 0, true, null, lobby.Build);

		[Fact]
		public async Task BanRemovesTheMemberAndRefusesTheRejoin()
		{
		}

		[Fact]
		public async Task KickAllowsTheRejoin()
		{
		}

		[Fact]
		public async Task NonHostCannotBan()
		{
		}

		[Fact]
		public async Task BanSetRoundTripsThroughLiveState()
		{
		}

		[Fact]
		public void OldStateWithoutTheFieldRestoresEmpty()
		{
		}
	}
}
