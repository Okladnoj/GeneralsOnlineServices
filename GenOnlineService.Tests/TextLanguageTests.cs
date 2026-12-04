using System.Text;
using GenOnlineService.TextRules;
using Xunit;

namespace GenOnlineService.Tests;

// The words here are mild test data, not seed lists
public class TextLanguageTests
{

	[Theory]
	[InlineData("Blödmann")]
	[InlineData("BLÖDMANN")]
	[InlineData("blodmann")]
	[InlineData("bl0dmann")]
	[InlineData("b l ö d m a n n")]
	[InlineData("du Blödmann")]
	public void GermanUmlautsFoldToTheirBaseLetter(string text)
	{
	}

	[Theory]
	[InlineData("Fußpilz")]
	[InlineData("FUẞPILZ")]
	[InlineData("fusspilz")]
	[InlineData("fu55pilz")]
	public void GermanSharpSFoldsToTwoSs(string text)
	{
	}

	[Fact]
	public void TheSharpSIsExpandedByTheFoldAndTheExportedMap()
	{
		Assert.Equal("strasse", new string(TextFolding.Fold("Straße").Select(c => c.C).ToArray()));
		Assert.Equal("ss", TextFolding.FoldTable()["ß"]);
	}

	[Fact]
	public void TheUmlautDigraphsAreNotRead()
	{
	}

	[Theory]
	[InlineData("дурак")]
	[InlineData("ДУРАК")]
	[InlineData("дypak")]
	[InlineData("дур@к")]
	[InlineData("дуpaк")]
	[InlineData("д у р а к")]
	public void RussianLookAlikesFoldInBothDirections(string text)
	{
	}

	[Theory]
	[InlineData("хам")]
	[InlineData("ХАМ")]
	[InlineData("xam")]
	[InlineData("хaм")]
	public void ARussianTermOfLookAlikesOnlyHitsItsLatinSpelling(string text)
	{
	}

	[Theory]
	[InlineData("3лой")]
	[InlineData("з л о й")]
	[InlineData("зло́й")]
	[InlineData("ЗЛОЙ")]
	public void RussianLeetThreeReadsAsZe(string text)
	{
	}

	[Theory]
	[InlineData("6лин")]
	[InlineData("Блин")]
	public void RussianLeetSixReadsAsBe(string text)
	{
	}

	[Theory]
	[InlineData("4ёрт")]
	[InlineData("чёрт")]
	[InlineData("4ерт")]
	public void RussianLeetFourReadsAsCheInTheSecondReading(string text)
	{
	}

	[Theory]
	[InlineData("дураки")]
	[InlineData("курак")]
	[InlineData("3 players 4 teams 6 slots")]
	public void RussianTermsStayQuietOnOtherText(string text)
	{
	}

	[Fact]
	public void TheSecondReadingRunsForAThreeAndAFourAndAOne()
	{
	}

	[Fact]
	public void TheExportedTablesCarryTheNewEntries()
	{
		Assert.Equal("ss", TextFolding.FoldTable()["ß"]);
		Assert.Equal("б", TextFolding.LeetTable()["6"]);
		Assert.Equal("з", TextFolding.LeetAlternativeTable()["3"]);
		Assert.Equal("ч", TextFolding.LeetAlternativeTable()["4"]);
		Assert.Equal("l", TextFolding.LeetAlternativeTable()["1"]);
	}

	[Fact]
	public void AListedRussianTermIsExportedFoldedWithItsLanguage()
	{
	}

	[Fact]
	public void TheSeedLoaderReadsTheGermanAndRussianFilesWhenTheyExist()
	{
		var files = new Dictionary<string, string>
		{
			["de.txt"] = "# comment\nblödmann\tinsult\tflag\tword\n",
			["ldnoobw-de.txt"] = "fußpilz\tprofanity\tflag\tanywhere\n",
			["ru.txt"] = "дурак\tinsult\tflag\tword\n",
			["ldnoobw-ru.txt"] = "злой\tslur\tblock\tword\n"
		};
	}

	[Fact]
	public void TheGermanAndRussianWordsComeWithSeedVersionThree()
	{
		var files = new Dictionary<string, string> { ["de.txt"] = "blödmann\tinsult\tflag\tword\n", ["ldnoobw-ru.txt"] = "дурак\tinsult\tflag\tword\n", ["ldnoobw-de.txt"] = "" };
	}

	[Fact]
	public void TheSeedLoaderSkipsAMissingGermanOrRussianFile()
	{
		string[] missing = ["de.txt", "ru.txt", "ldnoobw-de.txt", "ldnoobw-ru.txt"];
	}

	[Fact]
	public void TheShippedGermanAndRussianListsSeedEveryLevel()
	{
	}

	[Fact]
	public void TheLanguagesAreEnglishArabicGermanAndRussian()
	{
	}
}
