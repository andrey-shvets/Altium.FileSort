using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.FileSorting;
using BenchmarkDotNet.Attributes;

namespace Practice.FileSort.Benchmarks.Benchmarks;

[MemoryDiagnoser]
public class FileSorterFileSizeBenchmarks : BenchmarkBase
{
    private TestFileGenerator Generator { get; set; } = null!;
    private FileSorter Sorter { get; set; } = null!;
    private string InputPath { get; set; } = null!;
    private string OutputPath { get; set; } = null!;

    [Params(10, 50, 100)]
    public int FileSizeMb { get; set; }

    [IterationSetup]
    public void IterationSetup()
    {
        var configuration = new LargeSortConfiguration()
        {
            MaxAllowedFileSize = FileSize.FromMegabytes(FileSizeMb + 1)
        };

        Sorter = new FileSorter(configuration);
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
    public async Task GenerateFile()
    {
        await Sorter.SortFile(InputPath, OutputPath);
    }
}
