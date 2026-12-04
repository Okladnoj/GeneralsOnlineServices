using GenOnlineService.Realtime;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenOnlineService.Tests;

public class PortalListProbeTests
{
	private static async Task<long> AddUser(AppDbContext db, string name, int tag)
	{
		DateTime now = DateTime.UtcNow;
		var user = new User { Username = name, UsernameNormalized = NameNormalizer.Normalize(name), NameTag = tag, Email = name + "@example.org", EmailNormalized = NameNormalizer.Normalize(name + "@example.org"), CreatedAt = now, UpdatedAt = now };
		db.Users.Add(user);
		await db.SaveChangesAsync();
		return user.ID;
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task TheLiveLogReadsPublicLinesAfterTheCursorOldestFirst(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();
		long sender = await AddUser(db, "Sniper", 1234);
		long friend = await AddUser(db, "Friend", 4321);
		DateTime old = DateTime.UtcNow.AddMinutes(-5);
		DateTime now = DateTime.UtcNow;

		var first = new ChatMessage { Kind = ChatMessageKinds.Channel, ChannelID = 1, SenderID = sender, Type = ChatMessageTypes.Chat, Content = "first", CreatedAt = old };
		var second = new ChatMessage { Kind = ChatMessageKinds.Channel, ChannelID = 1, SenderID = sender, Type = ChatMessageTypes.Chat, Content = "second", CreatedAt = old };
		var other = new ChatMessage { Kind = ChatMessageKinds.Channel, ChannelID = 2, SenderID = friend, Type = ChatMessageTypes.Chat, Content = "elsewhere", CreatedAt = now };
		var direct = new ChatMessage { Kind = ChatMessageKinds.Direct, SenderID = sender, RecipientID = friend, Type = ChatMessageTypes.Chat, Content = "private", CreatedAt = now };
		var third = new ChatMessage { Kind = ChatMessageKinds.Channel, ChannelID = 1, SenderID = sender, Type = ChatMessageTypes.Chat, Content = "third", CreatedAt = now };
		foreach (ChatMessage message in new[] { first, second, other, direct, third })
		{
			db.ChatMessages.Add(message);
			await db.SaveChangesAsync();
		}

		Assert.Equal(third.ID, await Database.Chat.LastMessageId(db));
		Assert.Equal(["second", "elsewhere", "third"], (await Database.Chat.GetLogAfter(db, null, null, null, first.ID, null, 50)).Select(m => m.Content));
		Assert.Equal(["second", "third"], (await Database.Chat.GetLogAfter(db, ChatMessageKinds.Channel, 1, null, first.ID, null, 50)).Select(m => m.Content));
		Assert.Equal(["elsewhere"], (await Database.Chat.GetLogAfter(db, null, null, friend, 0, null, 50)).Select(m => m.Content));
		Assert.Equal(["elsewhere", "third"], (await Database.Chat.GetLogAfter(db, null, null, null, 0, now.AddSeconds(-30), 50)).Select(m => m.Content));
		Assert.Equal(["first"], (await Database.Chat.GetLogAfter(db, null, null, null, 0, null, 1)).Select(m => m.Content));
	}

	[ProbeTheory]
	[MemberData(nameof(ProbeDatabase.Providers), MemberType = typeof(ProbeDatabase))]
	public async Task TheConnectionReportsOfAPlayerPageNewestFirstWithTheirCount(string provider)
	{
		await using ProbeDatabase? probe = await ProbeDatabase.Create(provider);
		if (probe == null) return;
		await using AppDbContext db = probe.Open();
		DateTime start = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
		for (int i = 0; i < 5; i++)
		{
			db.ConnectionReports.Add(new ConnectionReport { ReporterID = i % 2 == 0 ? 10 : 20, TargetUserID = i % 2 == 0 ? 20 : 10, LobbyID = 7, Attempt = i + 1, CreatedAt = start, UpdatedAt = start.AddMinutes(i) });
		}
		db.ConnectionReports.Add(new ConnectionReport { ReporterID = 30, TargetUserID = 40, LobbyID = 7, CreatedAt = start, UpdatedAt = start.AddHours(1) });
		await db.SaveChangesAsync();

		(List<ConnectionReport> page, int total) = await Database.ConnectionReports.PageByPlayer(db, 10, 2, 2);
		Assert.Equal(5, total);
		Assert.Equal([3, 2], page.Select(r => r.Attempt));
		(List<ConnectionReport> last, _) = await Database.ConnectionReports.PageByPlayer(db, 10, 4, 2);
		Assert.Equal([1], last.Select(r => r.Attempt));
	}
}
