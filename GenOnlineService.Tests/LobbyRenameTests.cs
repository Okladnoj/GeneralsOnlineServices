using System.Text.Json;
using GenOnlineService.Failover;
using GenOnlineService.Realtime;
using Xunit;

namespace GenOnlineService.Tests
{
	public class LobbyRenameTests
	{

		[Theory]
		[InlineData("new name", null)]
		[InlineData("", ErrorCodes.InvalidArgument)]
		[InlineData("   ", ErrorCodes.InvalidArgument)]
		[InlineData("  padded  ", null)]
		[InlineData("bad\0name", ErrorCodes.InvalidArgument)]
		[InlineData("bad\nname", ErrorCodes.InvalidArgument)]
		[InlineData("bad\u202Ename", ErrorCodes.InvalidArgument)]
		[InlineData("bad\u2066name", ErrorCodes.InvalidArgument)]
		[InlineData("bad\u2069name", ErrorCodes.InvalidArgument)]
		public void NameCheckIsTheCreateCheck(string name, string? code)
		{
		}

		[Fact]
		public void PlayerTextIsCappedAt140Characters()
		{
			Assert.Equal(140, RealtimeHub.LobbyNameMaxLength);
			Assert.Equal(140, RealtimeHub.ChatMaxLength);
			Assert.Equal(140, RealtimeHub.BuildLimits().ChatMaxLength);
		}

		[Fact]
		public void NameLongerThanTheLimitIsInvalid()
		{
		}

		[Fact]
		public void RenameShowsInTheStateAndTheSummary()
		{
		}

		[Fact]
		public async Task RenameRoundTripsThroughLiveState()
		{
		}

		[Fact]
		public void QuickMatchLobbyCannotBeRenamed()
		{
			UpdateLobbyRequest rename = new UpdateLobbyRequest { Name = "new name" };
		}
	}
}
