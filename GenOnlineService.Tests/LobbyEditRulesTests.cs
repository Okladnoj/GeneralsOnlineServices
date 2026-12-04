using GenOnlineService.Failover;
using GenOnlineService.Realtime;
using Xunit;

namespace GenOnlineService.Tests
{
	public class LobbyEditRulesTests
	{

		[Fact]
		public void LobbyRemembersWhetherItTracksStats()
		{
		}

		[Fact]
		public void QuickMatchRefusesPasswordAndVisibilityChanges()
		{

			UpdateLobbyRequest visibility = new() { Visibility = LobbyVisibility.Friends };
		}

		[Fact]
		public void OnlyGameTermsResetReadyFlagsAndThePendingStart()
		{
			Assert.False(RealtimeHub.ChangesGameTerms(new UpdateLobbyRequest { Visibility = LobbyVisibility.Friends }));
			Assert.False(RealtimeHub.ChangesGameTerms(new UpdateLobbyRequest { Name = "new" }));
			Assert.True(RealtimeHub.ChangesGameTerms(new UpdateLobbyRequest { Map = new UpdateLobbyMap { Name = "m", Path = "p", MaxPlayers = 2 } }));
			Assert.True(RealtimeHub.ChangesGameTerms(new UpdateLobbyRequest { Settings = new UpdateLobbySettings { StartingCash = 5000 } }));
			Assert.True(RealtimeHub.ChangesGameTerms(new UpdateLobbyRequest { Visibility = LobbyVisibility.Friends, Settings = new UpdateLobbySettings { AllowObservers = false } }));
		}

		[Theory]
		[InlineData(PresenceStatus.Invisible, 5, 5, true)]
		[InlineData(PresenceStatus.Invisible, 5, 6, false)]
		[InlineData(PresenceStatus.Online, 5, 6, true)]
		[InlineData(PresenceStatus.DoNotDisturb, 5, 6, true)]
		public void InvisibleMembersShowInTheChannelListOfNoOneButThemselves(PresenceStatus status, long viewer, long member, bool shown)
		{
			Assert.Equal(shown, RealtimeHub.ChannelVisibleTo(viewer, member, status));
		}
	}
}
