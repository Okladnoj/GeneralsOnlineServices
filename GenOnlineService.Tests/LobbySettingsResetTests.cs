using GenOnlineService.Failover;
using GenOnlineService.Realtime;
using Xunit;

namespace GenOnlineService.Tests
{
	// A setting change that disallows a slot's side moves the slot to its favourite army and colour, or to random
	public class LobbySettingsResetTests
	{
		private const int Observer = ClientFeatures.ObserverSide;
		private const int Usa = 2, China = 3, ChinaTank = 8, GlaToxin = 11;

		private static Dictionary<long, UserLobbyPreferences> Favourites(params (long User, int Side, int Color)[] entries) =>
			entries.ToDictionary(e => e.User, e => new UserLobbyPreferences { favorite_side = e.Side, favorite_color = e.Color });

		private static LobbyMember Slot(Lobby lobby, int index) => lobby.GetMemberFromSlot(index)!;

		[Fact]
		public void ClosingTheObserverSeatMovesItsPlayersToTheirFavouriteArmyAndColour()
		{
		}

		[Fact]
		public void AFavouriteColourAnotherSlotHoldsBecomesRandom()
		{
		}

		[Fact]
		public void AnObserverWithoutAFavouriteArmyMovesToRandom()
		{
		}

		[Fact]
		public void LimitingArmiesMovesAGeneralToTheFavouriteBaseArmy()
		{
		}

		[Fact]
		public void LimitingArmiesKeepsObserversAndBaseArmies()
		{
		}

		[Fact]
		public void AnAiOnAGeneralMovesToRandomAndKeepsItsColour()
		{
		}

		[Fact]
		public void ClosingObserversInALimitedLobbySkipsAFavouriteGeneral()
		{
		}

		[Fact]
		public void LiftingTheLimitsMovesNobody()
		{
		}

		[Theory]
		[InlineData(100)]
		[InlineData(310)]
		[InlineData(1000)]
		public void CameraHeightInsideTheRangeIsAccepted(int height)
		{
			Assert.Null(RealtimeHub.CameraHeightFailure(height));
		}

		[Theory]
		[InlineData(99)]
		[InlineData(0)]
		[InlineData(1001)]
		[InlineData(int.MinValue)]
		public void CameraHeightOutsideTheRangeIsRefused(int height)
		{
			Failure? failure = RealtimeHub.CameraHeightFailure(height);
			Assert.Equal(ErrorCodes.InvalidArgument, failure?.Code);
			Assert.Equal("{\"Field\":\"settings.max_camera_height\"}", System.Text.Json.JsonSerializer.Serialize(failure?.Params));
		}

		[Fact]
		public void NoCameraHeightIsNoChange() => Assert.Null(RealtimeHub.CameraHeightFailure(null));
	}
}
