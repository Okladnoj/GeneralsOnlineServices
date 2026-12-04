using Database;
using Xunit;

namespace GenOnlineService.Tests;

// Imported names keep what the player chose: a collision gets the next free tag, a broken name is cleaned before that
public class ImportUsernameTests
{
	private static Dictionary<long, int> Tags(params (long Id, string Name)[] inOrder) => ImportUsernames.AssignTags(inOrder);

	[Fact]
	public void TheFirstHolderKeepsTagOneAndAnEqualNameGetsTagTwo()
	{
		Dictionary<long, int> tags = Tags((7, "Bob"), (3, "bob"));
		Assert.Equal(1, tags[7]);
		Assert.Equal(2, tags[3]);
	}

	[Fact]
	public void LookAlikeNamesTakeTheNextTagInUserIdOrder()
	{
		Dictionary<long, int> tags = Tags((1, "Anna"), (9, "anna"), (4, "Аnna"));
		Assert.Equal(1, tags[1]);
		Assert.Equal(2, tags[4]);
		Assert.Equal(3, tags[9]);
	}

	[Fact]
	public void NamesThatDoNotMeetBothKeepTagOne()
	{
		Dictionary<long, int> tags = Tags((1, "Anna"), (2, "Bert"));
		Assert.Equal(1, tags[1]);
		Assert.Equal(1, tags[2]);
	}

	[Fact]
	public void OuterWhitespaceAndNulAreRemoved()
	{
		Assert.Equal(("Bob", UsernameCleaning.Trimmed), ImportUsernames.Clean("  Bo\0b "));
		Assert.Equal(("Bob", UsernameCleaning.Unchanged), ImportUsernames.Clean("Bob"));
	}

	[Fact]
	public void ALongNameIsShortenedWithoutSplittingACharacter()
	{
		(string? name, UsernameCleaning kind) = ImportUsernames.Clean(new string('a', 31) + "\U0001F600" + "tail");
		Assert.Equal(UsernameCleaning.Shortened, kind);
		Assert.Equal(new string('a', 31), name);
		Assert.True(name!.Length <= User.UsernameMaxLength);
	}

	[Fact]
	public void ANameEmptyAfterCleaningIsReplaced()
	{
		Assert.Equal(((string?)null, UsernameCleaning.Replaced), ImportUsernames.Clean(" \0 "));
		Assert.Equal(((string?)null, UsernameCleaning.Replaced), ImportUsernames.Clean(null));
	}

	[Fact]
	public void ACleanedNameThatCollidesGetsATag()
	{
		(string? cleaned, _) = ImportUsernames.Clean(" Bob ");
		Dictionary<long, int> tags = Tags((5, "Bob"), (2, cleaned!));
		Assert.Equal(1, tags[5]);
		Assert.Equal(2, tags[2]);
	}
}
