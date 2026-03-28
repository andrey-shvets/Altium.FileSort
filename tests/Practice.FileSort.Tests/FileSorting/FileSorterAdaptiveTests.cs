using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.FileSorting;
using Practice.FileSort.FileSorting.SortingStrategies;
using Practice.FileSort.Logging;
using static Practice.FileSort.Tests.Tools.CustomAssertions;

namespace Practice.FileSort.Tests.FileSorting;

[NotInParallel]
public class FileSorterAdaptiveTests : FileSorterBase
{
    [Test]
    public async Task FileSizeAdaptiveSorting_SortsInMemory_WhenFileIsSmall()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        var targetSizeMb = 0.5;
        var highThreshold = (targetSizeMb * 2).Mb();

        var configuration = Configuration with
        {
            MaxAllowedFileSize = 2.Mb()
        };

        var generator = new TestFileGenerator(configuration, logger: LoggerCreator.CreateConsole<TestFileGenerator>());

        generator.Generate(inputPath, targetSizeMb.Mb());

        var logger = LoggerCreator.CreateConsole<FileSorter>();

        var highThresholdStrategy = new FileSizeAdaptiveSorting(fileSizeThreshold: highThreshold);

        var sorter = new FileSorter(configuration, highThresholdStrategy, logger);
        await sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task FileSizeAdaptiveSorting_SortsUsingDiskSpace_WhenFileIsBig()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        var targetSizeMb = 0.5;
        var lowThreshold = (targetSizeMb / 2).Mb();

        var configuration = Configuration with
        {
            MaxAllowedFileSize = 2.Mb()
        };

        var generator = new TestFileGenerator(configuration, logger: LoggerCreator.CreateConsole<TestFileGenerator>());

        generator.Generate(inputPath, targetSizeMb.Mb());

        var logger = LoggerCreator.CreateConsole<FileSorter>();

        var lowThresholdStrategy = new FileSizeAdaptiveSorting(fileSizeThreshold: lowThreshold);

        var sorter = new FileSorter(configuration, lowThresholdStrategy, logger);
        await sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task MemoryAdaptiveSorting_SortsInMemory_WhenRAMIsAvaliable()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        var targetSize = 0.5.Mb();
        var ramUsageSafetyFactor = 0.5;

        var configuration = Configuration with
        {
            MaxAllowedFileSize = 2.Mb()
        };

        var generator = new TestFileGenerator(configuration, logger: LoggerCreator.CreateConsole<TestFileGenerator>());

        generator.Generate(inputPath, targetSize);

        var logger = LoggerCreator.CreateConsole<FileSorter>();

        var strategy = new MemoryAdaptiveSorting(ramUsageSafetyFactor: ramUsageSafetyFactor);

        var sorter = new FileSorter(configuration, strategy, logger);
        await sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }

    [Test]
    public async Task MemoryAdaptiveSorting_SortsUsingDiskSpace_WhenRAMIsNotAvaliable()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        var targetSize = 0.5.Mb();
        var ramUsageSafetyFactor = 0.000001; // ≈ 0.0001% of free RAM, on 64 GB ≈ 64 KB

        var configuration = Configuration with
        {
            MaxAllowedFileSize = 2.Mb()
        };

        var generator = new TestFileGenerator(configuration, logger: LoggerCreator.CreateConsole<TestFileGenerator>());

        generator.Generate(inputPath, targetSize);

        var logger = LoggerCreator.CreateConsole<FileSorter>();

        var strategy = new MemoryAdaptiveSorting(ramUsageSafetyFactor: ramUsageSafetyFactor);

        var sorter = new FileSorter(configuration, strategy, logger);
        await sorter.SortFile(inputPath, outputPath);

        await AssertOutputContainsAllInputLines(inputPath, outputPath);
        await AssertFileLinesAreSorted(outputPath);
    }
}
