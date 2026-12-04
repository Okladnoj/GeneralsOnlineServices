using System.Text.Json;
using GenOnlineService.Realtime;
using GenOnlineService.TextRules;
using Xunit;

namespace GenOnlineService.Tests;

public class ChatTextRulesTests
{
	// "shit" is a flag word, "fuck" a block word in the seed lists the defaults carry
	[Theory]
	[InlineData("what the shit")]
	[InlineData("SHIT happens")]
	public void FlagWordsDoNotRefuseChat(string text)
	{
	}

	[Fact]
	public void ExtremeBlockWordsStillRefuseChat()
	{
	}

	[Fact]
	public void CleanChatPasses()
	{
	}

	[Theory]
	[InlineData("fuck", TextOutcomes.Block)]
	[InlineData("shitlord", TextOutcomes.Block)]
	[InlineData("admin", TextOutcomes.Block)]
	[InlineData("Gandalf", TextOutcomes.Allow)]
	public void DisplayNamesAreCheckedAsBefore(string name, string outcome)
	{
	}

	[Theory]
	[InlineData("fuck lobby", true)]
	[InlineData("shit lobby", false)]
	[InlineData("friendly lobby", false)]
	public void LobbyNamesAreCheckedAsBefore(string name, bool refused)
	{
	}

	private static string Json(object parameters) => JsonSerializer.Serialize(parameters, RealtimeJson.Create());

	[Fact]
	public void ChatRefusalCarriesTheCategoryAndNeverTheWord()
	{
	}

	[Fact]
	public void RefusalCarriesTheStaffMessageOfTheChatKind()
	{
	}

	[Fact]
	public void ChatRefusalCategoryIsCustomWhenOnlyNameWordsMatched()
	{
	}

	[Theory]
	[InlineData("fuck", "profanity")]
	[InlineData("admin", "impersonation")]
	public void DisplayNameRefusalCarriesTheCategory(string name, string category)
	{
	}

	[Fact]
	public void LobbyNameRefusalCarriesTheCategoryAndNeverTheWord()
	{
	}

	[Fact]
	public void RuleMessageRoundTripsAndStaysOutOfTheDefaults()
	{
		Assert.All(TextDecisionTable.Defaults.Kinds.Values, k => Assert.Null(k.Message));
		TextDecisionTable table = TextRuleTestSets.WithChat(new TextKindDecisions { Cells = TextDecisionTable.Cells((TextWordClasses.BlockWords, TextOutcomes.Block)), Message = "Be kind." });
		Assert.Equal("Be kind.", TextDecisionTable.Parse(TextDecisionTable.Serialize(table)).Table!.Kinds[TextKinds.Chat].Message);
	}

	[Theory]
	[InlineData(201)]
	[InlineData(0)]
	public void RuleMessageLengthIsBounded(int length)
	{
		Assert.NotNull(TextDecisionTable.Parse(TableWithMessage(new string('x', length))).Error);
		Assert.Null(TextDecisionTable.Parse(TableWithMessage(new string('x', 200))).Error);
	}

	[Fact]
	public void RuleMessageIsPlainText()
	{
		Assert.NotNull(TextDecisionTable.Parse(TableWithMessage("line\nbreak")).Error);
	}

	private static string TableWithMessage(string message) =>
		TextDecisionTable.Serialize(new TextDecisionTable { Kinds = new Dictionary<string, TextKindDecisions> { [TextKinds.Chat] = TextDecisionTable.Defaults.Kinds[TextKinds.Chat] with { Message = message } } });
}
