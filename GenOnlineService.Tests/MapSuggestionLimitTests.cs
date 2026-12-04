using Xunit;

namespace GenOnlineService.Tests
{
	public class MapSuggestionLimitTests
	{
		private static readonly DateTimeOffset T0 = DateTimeOffset.UnixEpoch;

		[Fact]
		public void TheFirstSuggestionIsAllowed()
		{
			Assert.True(new MapSuggestionLimit().TryTake(T0, out long retry));
			Assert.Equal(0, retry);
		}

		[Fact]
		public void ASecondSuggestionWaitsTenSeconds()
		{
			MapSuggestionLimit limit = new();
			limit.TryTake(T0, out _);
			Assert.False(limit.TryTake(T0.AddSeconds(4), out long retry));
			Assert.Equal(6000, retry);
			Assert.True(limit.TryTake(T0.AddSeconds(10), out _));
		}

		[Fact]
		public void AtMostThreeSuggestionsFitInAMinute()
		{
			MapSuggestionLimit limit = new();
			Assert.True(limit.TryTake(T0, out _));
			Assert.True(limit.TryTake(T0.AddSeconds(10), out _));
			Assert.True(limit.TryTake(T0.AddSeconds(20), out _));
			Assert.False(limit.TryTake(T0.AddSeconds(30), out long retry));
			Assert.Equal(30000, retry);
			Assert.True(limit.TryTake(T0.AddSeconds(60), out _));
		}

		[Fact]
		public void ARefusedSuggestionDoesNotCount()
		{
			MapSuggestionLimit limit = new();
			limit.TryTake(T0, out _);
			limit.TryTake(T0.AddSeconds(5), out _);
			Assert.True(limit.TryTake(T0.AddSeconds(10), out _));
		}
	}
}
