using Practice.FileSort.FileSorting;
using Practice.FileSort.Tests.Tools;
using static Practice.FileSort.Tests.Tools.CustomAssertions;

namespace Practice.FileSort.Tests.FileSorting;

public class FileSorterSortLogicTests : FileSorterBase
{
    protected FileSorter Sorter { get; private set; } = null!;

    [Before(Test)]
    public async Task SetUp()
    {
        Sorter = new FileSorter(Configuration);
        await Task.CompletedTask;
    }

    [Test]
    public async Task SortFile_MultipleEntriesSameNumberDifferentStrings_SortsByStringFirst()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await new TestDataBuilder()
            .AddLine(1, "zebra")
            .AddLine(1, "apple")
            .AddLine(1, "mango")
            .WriteToFile(inputPath);

        await Sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task SortFile_MultipleEntriesSameStringDifferentNumbers_SortsByNumberAscending()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await new TestDataBuilder()
            .AddLine(5, "apple")
            .AddLine(2, "apple")
            .AddLine(10, "apple")
            .AddLine(1, "apple")
            .WriteToFile(inputPath);

        await Sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task SortFile_CapitalLettersInString_SortsBeforeLowercase()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await new TestDataBuilder()
            .AddLine(1, "zebra")
            .AddLine(2, "Apple")
            .AddLine(3, "apple")
            .AddLine(4, "Zebra")
            .WriteToFile(inputPath);

        await Sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task SortFile_SpecialCharactersInString_SortsPerAsciiValue()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await new TestDataBuilder()
            .AddLine(1, "zebra")
            .AddLine(2, "@zebra")
            .AddLine(3, "Zebra")
            .WriteToFile(inputPath);

        await Sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task SortFile_NumbersEmbeddedInString_ComparedAsCharacters()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await new TestDataBuilder()
            .AddLine(1, "item100")
            .AddLine(2, "item20")
            .AddLine(3, "item3")
            .WriteToFile(inputPath);

        await Sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task SortFile_LeadingSpacesInString_IncludedInComparison()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await new TestDataBuilder()
            .AddLine(1, " apple")
            .AddLine(2, "apple")
            .AddLine(3, "  apple")
            .WriteToFile(inputPath);

        await Sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task SortFile_UnicodeCharactersInString_SortsPerUnicodeOrdinal()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await new TestDataBuilder()
            .AddLine(1, "café")
            .AddLine(2, "cafe")
            .AddLine(3, "Café")
            .WriteToFile(inputPath);

        await Sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task SortFile_NumbersRangeZeroToLongMax_SortsNumericallyCorrect()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await new TestDataBuilder()
            .AddLine(9223372036854775807, "max")
            .AddLine(0, "zero")
            .AddLine(1, "one")
            .AddLine(1000000000000, "trillion")
            .WriteToFile(inputPath);

        await Sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task SortFile_StringPartEmpty_SortsBeforeNonEmpty()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await new TestDataBuilder()
            .AddLine(2, "apple")
            .AddLine(1, "")
            .AddLine(3, "")
            .WriteToFile(inputPath);

        await Sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task SortFile_SingleLine_LineWrittenToOutput()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await new TestDataBuilder()
            .AddLine(42, "single line")
            .WriteToFile(inputPath);

        await Sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }
}
