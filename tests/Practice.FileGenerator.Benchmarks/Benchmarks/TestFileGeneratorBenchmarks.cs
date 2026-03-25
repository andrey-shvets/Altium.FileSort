using Practice.FileSort.Abstractions;
using Practice.FileSort.Benchmarks;
using Practice.FileSort.FileGenerator;
using BenchmarkDotNet.Attributes;

namespace Practice.FileGenerator.Benchmarks.Benchmarks;

[MemoryDiagnoser]
public class TestFileGeneratorBenchmarks : BenchmarkBase
{
    private TestFileGenerator Generator { get; set; } = null!;
    private string OutputPath { get; set; } = null!;

    [Params(10, 50, 100)]
    public int FileSizeMb { get; set; }

    [IterationSetup]
    public void IterationSetup()
    {
        Generator = new TestFileGenerator();
        OutputPath = CreateOutputPath();
    }

    [IterationCleanup]
    public void IterationCleanup()
    {
        if (File.Exists(OutputPath))
            File.Delete(OutputPath);
    }

    [Benchmark]
    public void Generate_File()
    {
        var fileSize = FileSize.FromMegabytes(FileSizeMb);
        Generator.Generate(OutputPath, fileSize);
    }
}
