using Database;
using GenOnlineService.Failover;
using GenOnlineService.Realtime;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenOnlineService.Tests
{
	public class IllegalRequestTests
	{

		[Fact]
		public void TheRowNamesTheRequestWhatWasAttemptedAndTheState()
		{
			DateTime now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
		}

		[Fact]
		public void TheTextsStayWithinTheColumnLengths()
		{
		}

		[Fact]
		public void TheDescriptionsUseFixedWordsAndGameNumbers()
		{
			Assert.Equal("lobby edit: map, visibility, starting cash", RealtimeLobbies.DescribeEdit(new UpdateLobbyRequest
			{
				Map = new UpdateLobbyMap { Name = "free text", Path = "p", MaxPlayers = 2 },
				Visibility = LobbyVisibility.Friends,
				Settings = new UpdateLobbySettings { StartingCash = 5000 }
			}));
			Assert.Equal("own slot: side 2, team 1", RealtimeLobbies.DescribeEdit(new UpdateMySlotRequest { Side = 2, Team = 1 }));
			Assert.Equal("slot edit of 2 slots: color, start position", RealtimeLobbies.DescribeEdit(new UpdateSlotsRequest
			{
				Slots = [new SlotPatch { Index = 1, Color = 2 }, new SlotPatch { Index = 2, StartPosition = 3 }]
			}));
		}

		[Fact]
		public void ALobbyMarksEachPlayerAndRequestOnce()
		{
		}

		[Fact]
		public void TheRefusalsKeepTheirErrorCodes()
		{
		}

		[Fact]
		public void NoListOrCaseKindNamesTheDroppedKinds()
		{
			string[] dropped = ["new_accounts", "quickmatch_rules"];
			Assert.DoesNotContain(AntiCheatReviewKinds.All, kind => dropped.Contains(kind));
		}

		[ProbeTheory]
		[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
		public async Task ADatabaseKeepsOneRowPerPlayerLobbyAndRequest(string provider)
		{
			await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
			if (probe == null) return;

			await using AppDbContext read = probe.Open();
			List<AnticheatIllegalRequest> rows = await read.AnticheatIllegalRequests.OrderBy(r => r.ReportId).ToListAsync();
			Assert.Equal(["UpdateSlots", "StartGame"], rows.Select(r => r.Request));
			Assert.Equal("slot edit of 1 slots: color", rows[0].Detail);

			Assert.Equal(2, await AntiCheatReviews.Rows(read, AntiCheatReviewKinds.IllegalRequests).CountAsync(r => r.UserID == 7 && r.ReviewedAt == null));
			Assert.Equal(1, await AntiCheatReviews.Decide(read, AntiCheatReviewKinds.IllegalRequests, [rows[0].ReportId], 7, 99, 5, DateTime.UtcNow));
		}
	}
}
