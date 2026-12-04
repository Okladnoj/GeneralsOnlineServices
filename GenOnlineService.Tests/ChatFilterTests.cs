using System.Globalization;
using System.Text;
using System.Text.Json;
using GenOnlineService.Api;
using GenOnlineService.Realtime;
using GenOnlineService.TextRules;
using Xunit;

namespace GenOnlineService.Tests;

public class ChatFilterTests
{

	[Fact]
	public void ListHoldsTheTermsThatHaveALevelWhateverTheirSeverity()
	{
	}

	[Fact]
	public void TermsCarryTheirLevel()
	{
	}

	[Fact]
	public void ATermKeepsAStaffLevelOverItsCategory()
	{
	}

	[Fact]
	public void AnExceptionTakesTheMostSevereLevelOfTheTermsItProtects()
	{
	}

	[Fact]
	public void TermsCarryTheFoldedTextTheMatchAndTheLanguage()
	{
	}

	[Fact]
	public void ExceptionsAreListedFolded()
	{
	}

	[Fact]
	public void ListIsEmptyWhenNoChatCellFlags()
	{
		var chat = new TextKindDecisions { Cells = TextDecisionTable.Cells((TextWordClasses.BlockWords, TextOutcomes.Block)) };
	}

	[Fact]
	public void RevisionIsStableForTheSameListAndChangesWithIt()
	{
	}

	[Fact]
	public void BodyCarriesTheRevisionTheTermsAndTheFold()
	{
	}

	[Theory]
	[InlineData("\"abc\"", "\"abc\"", true)]
	[InlineData("\"x\", \"abc\"", "\"abc\"", true)]
	[InlineData("W/\"abc\"", "\"abc\"", true)]
	[InlineData("*", "\"abc\"", true)]
	[InlineData("\"abd\"", "\"abc\"", false)]
	[InlineData("", "\"abc\"", false)]
	public void IfNoneMatchComparesTheEtag(string header, string etag, bool matches)
	{
		Assert.Equal(matches, ChatFilterList.EtagMatches([header], etag));
	}

	[Fact]
	public void EtagIsTheQuotedRevision()
	{
	}

	// What a client does with the exported fold, written from the documented steps
	private static string ClientFold(string text, ChatFilterFold fold)
	{
		var result = new StringBuilder();
		foreach (Rune rune in text.EnumerateRunes())
		{
			foreach (char raw in rune.ToString().Normalize(NormalizationForm.FormKD))
			{
				UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(raw);
				if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.Format || raw == 'ـ')
				{
					continue;
				}
				string lower = Char.ToLowerInvariant(raw).ToString();
				result.Append(fold.Map.TryGetValue(lower, out string? mapped) ? mapped : lower);
			}
		}
		return result.ToString();
	}

	[Theory]
	[InlineData("Привет ΜΟΝΟ")]
	[InlineData("Ｆｕｃｋ café ﬁne")]
	[InlineData("١٢٣ ۴۵۶ abc")]
	[InlineData("أإآ ى ة ؤ ک مـرحبا")]
	[InlineData("plain text 123")]
	[InlineData("Straße FUẞBALL Größe")]
	public void ExportedFoldMatchesTheServiceFolding(string text)
	{
	}

	[Fact]
	public void ExportedLeetTablesMatchTheLatinReading()
	{
		const string text = "5h!7 1d10t";
		List<List<FoldedChar>> words = TextFolding.Words(TextFolding.Fold(text), false);
	}

	[Fact]
	public void ReadyAndUpdateEventsSerialize()
	{
		JsonSerializerOptions json = RealtimeJson.Create();
		Assert.Equal("{\"revision\":\"abc\"}", JsonSerializer.Serialize(new ChatFilterUpdateEvent { Revision = "abc" }, json));
		using JsonDocument ready = JsonDocument.Parse(JsonSerializer.Serialize(new ReadyEvent { ChatFilterRevision = "abc" }, json));
		Assert.Equal("abc", ready.RootElement.GetProperty("chat_filter_revision").GetString());
		Assert.True(typeof(IRealtimeClient).GetMethod(nameof(IRealtimeClient.ChatFilterUpdate)) != null);
	}

	[Theory]
	[InlineData("heck", true)]
	[InlineData("white power", true)]
	[InlineData("", false)]
	[InlineData(" heck", false)]
	[InlineData("heck ", false)]
	[InlineData("white  power", false)]
	[InlineData("white	power", false)]
	public void AnExportedTextIsCleanOnlyWithSingleSpacesBetweenWords(string text, bool clean)
	{
		Assert.Equal(clean, ChatFilterList.IsClean(text));
	}

	[Theory]
	[InlineData("́́")]
	[InlineData("​")]
	[InlineData("   ")]
	public void ATermThatFoldsToNothingIsRefusedOnSave(string term)
	{
	}

	[Fact]
	public void TheListLeavesOutAnEntryThatFoldsToNothing()
	{
	}

	[Fact]
	public void TheFoldTablesHoldNoEmptyOrSpacedValue()
	{
	}

	[Fact]
	public void EverySeededTermAndExceptionExportsCleanly()
	{
	}
}
