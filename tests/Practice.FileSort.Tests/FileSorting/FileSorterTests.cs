using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.FileSorting;
using Practice.FileSort.FileSorting.SortingStrategies;
using Practice.FileSort.Logging;
using static Practice.FileSort.Tests.Tools.CustomAssertions;

namespace Practice.FileSort.Tests.FileSorting;

[NotInParallel]
public class FileSorterTests : FileSorterBase
{
    private static int ChunkSizeMb { get; } = 10;

    [Test]
    [MethodDataSource(nameof(SortingDataSource))]
    public async Task SortFile_SortsInputFile_ByStringFirstThenByNumberAscending(ISorting sortingStrategy)
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        var targetSize = 0.5.Mb();

        var configuration = Configuration with
        {
            MaxAllowedFileSize = 2.Mb()
        };

        var generator = new TestFileGenerator(configuration, logger: LoggerCreator.CreateConsole<TestFileGenerator>());

        generator.Generate(inputPath, targetSize);

        var logger = LoggerCreator.CreateConsole<FileSorter>();

        var sorter = new FileSorter(configuration, sortingStrategy, logger);
        await sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    [MethodDataSource(nameof(SortingDataSource))]
    public async Task SortFile_SortsBigInputFile_ByStringFirstThenByNumberAscending(ISorting sortingStrategy)
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        var targetSize = (2.5 * ChunkSizeMb).Mb();

        var configuration = Configuration with
        {
            MaxAllowedFileSize = (5 * ChunkSizeMb).Gb()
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
        yield return new InMemoryParallelSorting();
        yield return new ExternalMergeSorting(ChunkSizeMb.Mb());
        yield return new ConcurrentExternalMergeSorting(ChunkSizeMb.Mb());
    }
}
