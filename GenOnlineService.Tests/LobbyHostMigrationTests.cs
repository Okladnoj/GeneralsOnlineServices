using System.Reflection;
using GenOnlineService.Failover;
using GenOnlineService.Realtime;
using Xunit;

namespace GenOnlineService.Tests
{
	public class LobbyHostMigrationTests
	{
		private const long Host = 1;
		private const long Guest = 2;
		private const long Third = 3;

		private sealed class ManualClock : TimeProvider
		{
			public DateTimeOffset Now = DateTimeOffset.UnixEpoch;
			public override DateTimeOffset GetUtcNow() => Now;
		}

		// Records every event a member receives with the receiving user
		public class Recorder : DispatchProxy
		{
			public long UserID;
			public List<(long UserID, object Event)> Log = null!;

			protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
			{
				Log.Add((UserID, args![0]!));
				return Task.CompletedTask;
			}

			public static IRealtimeClient For(long userID, List<(long UserID, object Event)> log)
			{
				IRealtimeClient client = Create<IRealtimeClient, Recorder>();
				Recorder recorder = (Recorder)(object)client;
				recorder.UserID = userID;
				recorder.Log = log;
				return client;
			}
		}

		private readonly ManualClock m_clock = new();
		private readonly List<(long UserID, object Event)> m_events = new();

		[Fact]
		public async Task HostMigrationPicksTheEarliestJoinerWhateverTheSlot()
		{
		}

		[Fact]
		public async Task JoinOrderSurvivesTheLiveState()
		{
		}
	}
}
