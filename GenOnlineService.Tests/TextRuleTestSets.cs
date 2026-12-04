using GenOnlineService.TextRules;

namespace GenOnlineService.Tests;

// Text rule sets for tests, with the default decision table unless a test gives its own
public static class TextRuleTestSets
{
	// The default table with the chat kind replaced
	public static TextDecisionTable WithChat(TextKindDecisions chat) =>
		new() { Kinds = new Dictionary<string, TextKindDecisions>(TextDecisionTable.Defaults.Kinds, StringComparer.Ordinal) { [TextKinds.Chat] = chat } };

	// The words a text can match, one per kind of word the facts tell apart, for building realistic facts
	public static readonly IReadOnlyList<TextTermInfo> WordKinds = BuildWordKinds();

	private static List<TextTermInfo> BuildWordKinds()
	{
		var words = new List<TextTermInfo>();
		long id = 1;
		return words;
	}

	public static TextRuleFacts FactsOf(string kind, IEnumerable<TextTermInfo> words) => TextRuleFacts.Of(kind, words.Select(w => new TextHit(w, "test", 0, 1)).ToList());
}
