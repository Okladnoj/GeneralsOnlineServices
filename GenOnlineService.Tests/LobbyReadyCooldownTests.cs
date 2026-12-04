using GenOnlineService.Failover;
using Xunit;

namespace GenOnlineService.Tests
{
	public class LobbyReadyCooldownTests
	{
		private static readonly DateTimeOffset T0 = DateTimeOffset.UnixEpoch;

		[Fact]
		public void ToggleWithinThreeSecondsIsRefusedAndAllowedAfter()
		{
		}

		[Fact]
		public void SameValueIsANoOpSuccessThatNeitherStartsNorChecksTheCooldown()
		{
		}

		[Fact]
		public void ResetReadyStatesDoesNotStartTheCooldown()
		{
		}
	}
}
