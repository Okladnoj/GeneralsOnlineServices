using GenOnlineService.TextRules;
using Xunit;

namespace GenOnlineService.Tests;

public class TextDecisionTableTests
{
	[Fact]
	public void TheStrongestCellOfTheMatchedClassesDecidesWithTheKindMessage()
	{
		var table = new TextDecisionTable
		{
			Kinds = new Dictionary<string, TextKindDecisions>
			{
				[TextKinds.Chat] = new TextKindDecisions { Cells = TextDecisionTable.Cells((TextCategories.Insult, TextOutcomes.Flag), (TextCategories.Slur, TextOutcomes.Block)), Message = "Be kind." }
			}
		};
		Assert.Equal(new TextRuleDecision(TextOutcomes.Flag, TextCategories.Insult, null), table.Decide(new TextRuleFacts { Kind = TextKinds.Chat, Insult = 1 }));
		Assert.Equal(new TextRuleDecision(TextOutcomes.Block, TextCategories.Slur, "Be kind."), table.Decide(new TextRuleFacts { Kind = TextKinds.Chat, Insult = 1, Slur = 2 }));
		Assert.Equal(TextOutcomes.Allow, table.Decide(new TextRuleFacts { Kind = TextKinds.LobbyName, Slur = 1 }).Outcome);
	}

	[Theory]
	[InlineData("{\"kinds\":{\"chat\":{\"cells\":{\"slur\":\"mute\"}}}}")]
	[InlineData("{\"kinds\":{\"chat\":{\"cells\":{\"swearing\":\"block\"}}}}")]
	[InlineData("{\"kinds\":{\"bio\":{\"cells\":{}}}}")]
	[InlineData("{\"kinds\":{\"chat\":{\"cells\":{},\"message\":\"\"}}}")]
	[InlineData("{\"kinds\":{\"chat\":{\"cells\":{}}},\"extra\":1}")]
	[InlineData("not json")]
	public void AnInvalidTableIsRefused(string json) => Assert.NotNull(TextDecisionTable.Parse(json).Error);

	[Fact]
	public void AKindLeftOutOfAStoredTableKeepsItsDefault()
	{
		TextDecisionTable table = TextDecisionTable.Parse("{\"kinds\":{\"chat\":{\"cells\":{\"slur\":\"block\"}}}}").Table!;
		Assert.Equal(TextOutcomes.Block, table.CellOf(TextKinds.DisplayName, TextWordClasses.FlagWords));
		Assert.Equal(TextOutcomes.Allow, table.CellOf(TextKinds.Chat, TextWordClasses.FlagWords));
		Assert.False(table.Filtering);
	}
}
