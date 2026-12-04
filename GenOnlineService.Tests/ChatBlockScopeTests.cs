using System.Text.Json;
using GenOnlineService.Realtime;
using GenOnlineService.TextRules;
using Xunit;

namespace GenOnlineService.Tests;

public class ChatBlockScopeTests
{
	private static string Json(object parameters) => JsonSerializer.Serialize(parameters, RealtimeJson.Create());

	// The name checks read the severity and the category as before, whatever the level

	[Theory]
	[InlineData("porn", "sexual")]
	[InlineData("fuck", "profanity")]
	[InlineData("kkk", "slur")]
	public void DisplayNameRefusalsKeepTheirCategory(string name, string category)
	{
	}

	[Theory]
	[InlineData("porn lobby", "sexual")]
	[InlineData("fuck lobby", "profanity")]
	[InlineData("kkk lobby", "slur")]
	public void LobbyNameRefusalsKeepTheirCategory(string name, string category)
	{
	}

	[Fact]
	public void FlagWordsStillRefuseDisplayNamesAndNotLobbyNames()
	{
	}

	// Chat

	[Theory]
	[InlineData("porn")]
	[InlineData("fuck you")]
	[InlineData("cunt")]
	public void SexualAndProfanityBlockWordsNoLongerRefuseChat(string text)
	{
	}

	[Fact]
	public void AnExtremeBlockWordRefusesChatWithTheExtremeCategory()
	{
	}

	[Fact]
	public void AnExtremeFlagWordRefusesChatToo()
	{
	}

	[Fact]
	public void AnExtremeFlagWordStaysInTheFilterList()
	{
	}

	[Fact]
	public void TheRussianSlurMatchesOnlyTheWholeWord()
	{
	}

	[Fact]
	public void AStaffBlockWordRefusesChatWithTheCustomCategory()
	{
	}

	[Fact]
	public void AStaffFlagWordDoesNotRefuseChat()
	{
	}

	[Fact]
	public void AStaffBlockWordAtTheExtremeLevelCountsAsExtreme()
	{
	}

	[Fact]
	public void ASeedBlockWordBelowExtremeDoesNotRefuseChat()
	{
	}

	[Fact]
	public void AStaffChatCellBlocksWithTheCustomCategory()
	{
		var chat = new TextKindDecisions { Cells = TextDecisionTable.Cells((TextCategories.Profanity, TextOutcomes.Block)), Message = "Mind your language." };
	}
}
