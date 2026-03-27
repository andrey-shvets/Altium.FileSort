using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.FileSorting;
using Practice.FileSort.FileSorting.SortingStrategies;
using Practice.FileSort.Logging;
using static Practice.FileSort.Tests.Tools.CustomAssertions;

namespace Practice.FileSort.Tests.FileSorting;

public class FileSorterTests : FileSorterBase
{
    [Test]
    [MethodDataSource(nameof(SortingDataSource))]
    public async Task SortFile_SortsInputFile_ByStringFirstThenByNumberAscending(ISorting sortingStrategy)
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        var targetSize = 0.5.Mb();

        var configuration = Configuration with
        {
            MaxAllowedFileSize = 1.Mb()
        };

        var generator = new TestFileGenerator(configuration, logger: LoggerCreator.CreateConsole<TestFileGenerator>());

        generator.Generate(inputPath, targetSize);

        var logger = LoggerCreator.CreateConsole<FileSorter>();

        var sorter = new FileSorter(configuration, sortingStrategy, logger);
        await sorter.SortFile(inputPath, outputPath);

        await AssertFileLineCountMatches(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    public static IEnumerable<ISorting> SortingDataSource()
    {
        yield return new SimpleSorting();
        yield return new InMemorySorting();
        yield return new ParallelInMemorySorting();
        yield return new ExternalMergeSortrting();
        yield return new StreamingExternalMergeSorting();
    }
}
