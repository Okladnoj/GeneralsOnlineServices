using GenOnlineService.TextRules;

namespace GenOnlineService.Tests;

// Text rule sets for tests, with the default decision table unless a test gives its own
public static class TextRuleTestSets
{
	// The default table with the chat kind replaced
	public static TextDecisionTable WithChat(TextKindDecisions chat) =>
		new() { Kinds = new Dictionary<string, TextKindDecisions>(TextDecisionTable.Defaults.Kinds, StringComparer.Ordinal) { [TextKinds.Chat] = chat } };

	public static TextRuleSet Set(IEnumerable<TextTermInfo> terms, IEnumerable<TextTermInfo>? exceptions = null, TextDecisionTable? table = null) =>
		new(terms, exceptions ?? [], "test", table ?? TextDecisionTable.Defaults);

	// The words a text can match, one per kind of word the facts tell apart, for building realistic facts
	public static readonly IReadOnlyList<TextTermInfo> WordKinds = BuildWordKinds();

	private static List<TextTermInfo> BuildWordKinds()
	{
		var words = new List<TextTermInfo>();
		long id = 1;
		foreach (string category in new[] { TextCategories.Slur, TextCategories.Sexual, TextCategories.Profanity, TextCategories.Insult })
		{
			foreach (string level in new[] { TextLevels.Extreme, TextLevels.Standard })
			{
				words.Add(new TextTermInfo(id++, "w" + id, TextLanguages.English, category, TextSeverities.Flag, TextMatchModes.Word, false, level, TextRuleSources.Seed));
				words.Add(new TextTermInfo(id++, "w" + id, TextLanguages.English, category, TextSeverities.Block, TextMatchModes.Word, false, level, TextRuleSources.Seed));
				words.Add(new TextTermInfo(id++, "w" + id, TextLanguages.English, category, TextSeverities.Block, TextMatchModes.Word, false, level, TextRuleSources.Staff));
			}
		}
		words.Add(new TextTermInfo(id++, "w" + id, TextLanguages.English, TextCategories.Impersonation, TextSeverities.Block, TextMatchModes.Word, false, null, TextRuleSources.Reserved));
		words.Add(new TextTermInfo(id++, "w" + id, TextLanguages.English, TextCategories.Reserved, TextSeverities.Block, TextMatchModes.Word, false, null, TextRuleSources.Reserved));
		return words;
	}

	public static TextRuleFacts FactsOf(string kind, IEnumerable<TextTermInfo> words) => TextRuleFacts.Of(kind, words.Select(w => new TextHit(w, "test", 0, 1)).ToList());
}
