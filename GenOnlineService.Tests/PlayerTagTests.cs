using GenOnlineService.Realtime;
using Microsoft.EntityFrameworkCore;
using GenOnlineService.Rest;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using System.Text.Json;
using Xunit;

namespace GenOnlineService.Tests;

public class PlayerTagTests
{
	private static readonly JsonSerializerOptions s_json = Json();

	private static JsonSerializerOptions Json()
	{
		JsonSerializerOptions options = new();
		RealtimeJson.Configure(options);
		return options;
	}

	private static IQueryCollection Query(string search) => new QueryCollection(new Dictionary<string, StringValues> { ["search"] = search });

	[Theory]
	[InlineData("Alice#42", "Alice", 42)]
	[InlineData("alice#0042", "alice", 42)]
	[InlineData(" Alice #7 ", "Alice", 7)]
	[InlineData("Alice#9999", "Alice", 9999)]
	public void ASearchWithATagReadsTheNameAndTheNumber(string search, string name, int tag)
	{
		(PlayerListArgs args, Failure? failure) = PlayerArgs.ReadList(Query(search));
		Assert.Null(failure);
		Assert.Equal(name, args.Search);
		Assert.Equal(tag, args.Tag);
	}

	[Theory]
	[InlineData("Alice#")]
	[InlineData("Alice#0")]
	[InlineData("Alice#12345")]
	[InlineData("Alice#4x")]
	[InlineData("Alice#-1")]
	[InlineData("#42")]
	public void ASearchWithABadTagIsInvalid(string search)
	{
		(_, Failure? failure) = PlayerArgs.ReadList(Query(search));
		Assert.NotNull(failure);
		Assert.Equal(ErrorCodes.InvalidArgument, failure.Value.Code);
	}

	[Fact]
	public void ASearchWithoutAHashStaysAPrefixSearch()
	{
		(PlayerListArgs args, Failure? failure) = PlayerArgs.ReadList(Query("Ali"));
		Assert.Null(failure);
		Assert.Equal("Ali", args.Search);
		Assert.Null(args.Tag);
	}

	[Fact]
	public void AMemberOmitsTheTagWhenItIsZero()
	{
		Assert.Contains("\"tag\":\"0042\"", JsonSerializer.Serialize(RealtimeMembers.Of(1, "A", null, 42), s_json));
		Assert.DoesNotContain("tag", JsonSerializer.Serialize(RealtimeMembers.Of(1, "A", null, 0), s_json));
	}

	private static async Task<long> AddUser(AppDbContext db, string name, int tag)
	{
		User user = new User { Username = name, UsernameNormalized = NameNormalizer.Normalize(name), NameTag = tag, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
		db.Users.Add(user);
		await db.SaveChangesAsync();
		return user.ID;
	}
}
