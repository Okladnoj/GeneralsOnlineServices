using System.Text.Json;
using GenOnlineService.Failover;
using GenOnlineService.Realtime;
using Xunit;

namespace GenOnlineService.Tests
{
	public class ConnectionOrderTests
	{
		private static (string, bool)[] Candidates(PeerStepValues values) => values.Candidates.Select(c => (c.Transport, c.Relay)).ToArray();

		[Fact]
		public void SharedPairRacesGnsDirectAndThePlugin()
		{
			PeerStepValues values = ConnectionOrder.ValuesOf(ConnectionOrder.First, "eos", null);

			Assert.Equal(new[] { ("gns", false), ("eos", false) }, Candidates(values));
			Assert.Equal("gns", values.Transport);
			Assert.False(values.Relay);
			Assert.Equal(10, values.TimeoutS);
		}

		[Fact]
		public void PairWithoutSharedPluginStartsOnGnsDirect()
		{
			PeerStepValues values = ConnectionOrder.ValuesOf(ConnectionOrder.First, null, null);

			Assert.Equal(new[] { ("gns", false) }, Candidates(values));
			Assert.Equal(6, values.TimeoutS);
		}

		[Fact]
		public void RaceOrdersThePluginFirstWhenItWonLastTime()
		{
			PeerStepValues values = ConnectionOrder.ValuesOf(ConnectionOrder.First, "eos", "eos");

			Assert.Equal(new[] { ("eos", false), ("gns", false) }, Candidates(values));
			Assert.Equal("eos", values.Transport);
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void FailedFirstStepEndsOnTurnAlone(bool shared)
		{
			PeerPairState next = ConnectionOrder.OnRequest(ConnectionOrder.First, 1, shared)!.Value;
			PeerStepValues values = ConnectionOrder.ValuesOf(next, shared ? "eos" : null, "eos");

			Assert.Equal(ConnectionOrder.RelayStep, next.Step);
			Assert.Equal(new[] { ("gns", true) }, Candidates(values));
		}

		[Fact]
		public void PlainRequestRestartsTheSameStep()
		{
			PeerPairState next = ConnectionOrder.OnRequest(ConnectionOrder.First, null, true)!.Value;

			Assert.Equal(new PeerPairState(2, ConnectionOrder.RaceStep), next);
		}

		[Fact]
		public void PlainRequestSoonAfterARestartIsIgnored()
		{
			PeerPairs pairs = new();
			pairs.Restart(1, 2, false, true, 10_000);

			Assert.Null(pairs.Request(2, 1, null, true, 11_999));
			Assert.NotNull(pairs.Request(1, 2, null, true, 12_000));
			Assert.Null(pairs.Request(2, 1, null, true, 12_500));
		}

		[Fact]
		public void FailedAttemptIsNeverIgnoredForBeingSoon()
		{
			PeerPairs pairs = new();
			PeerPairState current = pairs.Restart(1, 2, false, true, 10_000);

			Assert.Equal(ConnectionOrder.RelayStep, pairs.Request(1, 2, current.Attempt, true, 10_001)!.Value.Step);
		}

		[Fact]
		public void WinnerIsStoredPerPairAndForgottenWithAMember()
		{
			PeerPairs pairs = new();
			pairs.SetWinner(2, 1, "eos");

			Assert.Equal("eos", pairs.Winner(1, 2));
			pairs.Forget(1);
			Assert.Null(pairs.Winner(1, 2));
		}

		[Fact]
		public async Task ReportPeerTransportRecordsTheCallersLinkAsConnected()
		{
		}

		[Fact]
		public async Task WinnerRoundTripsThroughLiveState()
		{
		}
	}
}
