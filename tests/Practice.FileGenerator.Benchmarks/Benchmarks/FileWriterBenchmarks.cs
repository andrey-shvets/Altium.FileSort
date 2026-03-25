using Practice.FileSort.Abstractions;
using Practice.FileSort.Benchmarks;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.FileGenerator.Generators.FileWriters;
using Practice.FileSort.FileGenerator.Generators.LineGenerators;
using BenchmarkDotNet.Attributes;

namespace Practice.FileGenerator.Benchmarks.Benchmarks;

[MemoryDiagnoser]
public class FileWriterBenchmarks : BenchmarkBase
{
    private TestFileGenerator Generator { get; set; } = null!;
    private string OutputPath { get; set; } = null!;
    private ILineGenerator LineGenerator { get; } = new CachedWordsLineGenerator();

    [ParamsSource(nameof(LineGenerators))]
    public StrategySetup<IFileWriter> FileWriterStrategy { get; set; } = null!;

    [Params(50, 100)]
    public int FileSizeMb { get; set; }

    public IEnumerable<StrategySetup<IFileWriter>> LineGenerators()
    {
        yield return new StrategySetup<IFileWriter>(new StreamFileWriter(LineGenerator));
        yield return new StrategySetup<IFileWriter>(new BufferedFileWriter(LineGenerator));
    }

    [IterationSetup]
    public void IterationSetup()
    {
        var configuration = new TestFileGenerationConfiguration()
        {
            MaxAllowedFileSize = FileSize.FromMegabytes(FileSizeMb + 1)
        };

        var fileWriter = FileWriterStrategy.Strategy;

        Generator = new TestFileGenerator()
        {
            Configuration = configuration,
            FileWriter = fileWriter
        };

        OutputPath = CreateOutputPath();
    }

    [IterationCleanup]
    public void IterationCleanup()
    {
        if (File.Exists(OutputPath))
            File.Delete(OutputPath);
    }

    [Benchmark]
    public void GenerateLine()
    {
        var fileSize = FileSize.FromMegabytes(FileSizeMb);
        Generator.Generate(OutputPath, fileSize);
    }
}
