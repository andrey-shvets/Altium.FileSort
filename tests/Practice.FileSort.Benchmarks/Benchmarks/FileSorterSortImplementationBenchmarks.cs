using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.FileSorting;
using Practice.FileSort.FileSorting.SortingStrategies;
using BenchmarkDotNet.Attributes;

namespace Practice.FileSort.Benchmarks.Benchmarks;

[MemoryDiagnoser]
public class FileSorterSortImplementationBenchmarks : BenchmarkBase
{
    private TestFileGenerator Generator { get; set; } = null!;
    private FileSorter Sorter { get; set; } = null!;
    private string InputPath { get; set; } = null!;
    private string OutputPath { get; set; } = null!;

    [ParamsSource(nameof(SortingStrategies))]
    public StrategySetup<ISorting> SortingImplementation { get; set; } = null!;

    public int FileSizeMb { get; set; } = 128;

    public IEnumerable<StrategySetup<ISorting>> SortingStrategies()
    {
        yield return new StrategySetup<ISorting>(new SimpleSorting());
        yield return new StrategySetup<ISorting>(new InMemorySorting());
        yield return new StrategySetup<ISorting>(new InMemoryParallelSorting());
        yield return new StrategySetup<ISorting>(new ExternalMergeSorting());
        yield return new StrategySetup<ISorting>(new StreamingExternalMergeSorting());
        yield return new StrategySetup<ISorting>(new HighPerformanceExternalMergeSorting());
    }

    [IterationSetup]
    public void IterationSetup()
    {
        var configuration = new LargeSortConfiguration()
        {
            MaxAllowedFileSize = FileSize.FromMegabytes(FileSizeMb + 1)
        };

        var sortingStrategy = SortingImplementation.Strategy;

        Sorter = new FileSorter(configuration, sortingStrategy);
        InputPath = GenerateInputPath();
        OutputPath = GenerateOutputPath();

        var fileSize = FileSize.FromMegabytes(FileSizeMb);

        Generator = new TestFileGenerator(configuration);
        Generator.Generate(InputPath, fileSize);
    }

    [IterationCleanup]
    public void IterationCleanup()
    {
        if (File.Exists(InputPath))
            File.Delete(InputPath);

        if (File.Exists(OutputPath))
            File.Delete(OutputPath);
    }

    [Benchmark]
    public async Task SortFile()
    {
        await Sorter.SortFile(InputPath, OutputPath);
    }
}
