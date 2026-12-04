using Xunit;

namespace GenOnlineService.Tests
{
	public class MatchProbeScheduleTests
	{
		[Fact]
		public void FirstProbeWaitsOneToTwoMinutesAndIsSpread()
		{
			var random = new Random(1);
		}

		[Fact]
		public void LaterProbesKeepTheFiveToTenMinuteInterval()
		{
			var random = new Random(2);
		}
	}
}
