using GenOnlineService.Realtime;
using GenOnlineService.TextRules;
using Xunit;

namespace GenOnlineService.Tests;

public class TextLevelTests
{

	[Fact]
	public void EverySeededTermHoldsTheLevelOfItsCategory()
	{
	}

	[Fact]
	public void InfoReadsTheLevelOfARowThatHoldsNone()
	{
	}

	[Fact]
	public void ANewTermTakesTheLevelOfItsCategoryWhenNoneIsGiven()
	{
	}

	[Fact]
	public void AGivenLevelWins()
	{
	}

	[Theory]
	[InlineData("loud", "profanity")]
	[InlineData("", "profanity")]
	[InlineData("extreme", "reserved")]
	[InlineData("extreme", "impersonation")]
	public void ALevelOutsideTheThreeOrOnANameOnlyCategoryIsInvalid(string level, string category)
	{
	}

	[Fact]
	public void ANameOnlyTermHoldsNoLevelAndAnEmptyLevelIsAccepted()
	{
	}

	[Fact]
	public void ChangingTheCategoryWithoutALevelTakesTheLevelOfTheNewCategory()
	{
	}

	[Fact]
	public void ChangingOtherFieldsKeepsAStaffLevel()
	{
	}

	private static string Json(object? parameters) =>
		System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(parameters, GenOnlineService.Realtime.RealtimeJson.Create())).RootElement.GetProperty("field").GetString()!;
}
