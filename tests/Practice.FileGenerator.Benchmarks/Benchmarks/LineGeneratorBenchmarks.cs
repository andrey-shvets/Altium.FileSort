using Practice.FileSort.Abstractions;
using Practice.FileSort.Benchmarks;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.FileGenerator.Generators.FileWriters;
using Practice.FileSort.FileGenerator.Generators.LineGenerators;
using BenchmarkDotNet.Attributes;

namespace Practice.FileGenerator.Benchmarks.Benchmarks;

[MemoryDiagnoser]
public class LineGeneratorBenchmarks : BenchmarkBase
{
    private TestFileGenerator Generator { get; set; } = null!;
    private string OutputPath { get; set; } = null!;

    [ParamsSource(nameof(LineGenerators))]
    public StrategySetup<ILineGenerator> LineGeneratorStrategy { get; set; } = null!;

    [Params(50, 100)]
    public int FileSizeMb { get; set; }

    public IEnumerable<StrategySetup<ILineGenerator>> LineGenerators()
    {
        yield return new StrategySetup<ILineGenerator>(new RandomLineGenerator());
        yield return new StrategySetup<ILineGenerator>(new SpanLineGenerator());
        yield return new StrategySetup<ILineGenerator>(new CachedWordsLineGenerator());
    }

    [IterationSetup]
    public void IterationSetup()
    {
        var configuration = new TestFileGenerationConfiguration()
        {
            MaxAllowedFileSize = FileSize.FromMegabytes(FileSizeMb + 1)
        };

        var lineGenerator = LineGeneratorStrategy.Strategy;
        var fileWriter = new BufferedFileWriter(lineGenerator);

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
