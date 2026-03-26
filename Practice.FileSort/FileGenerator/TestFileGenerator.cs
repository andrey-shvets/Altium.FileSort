using System.Diagnostics;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator.Generators.FileWriters;
using Practice.FileSort.FileGenerator.Generators.LineGenerators;
using Practice.FileSort.Logging;
using Microsoft.Extensions.Logging;
using static Practice.FileSort.Tools.FileSortUtilities;
using static Practice.FileSort.Tools.ValidationTools;

namespace Practice.FileSort.FileGenerator;

public class TestFileGenerator
{
    public LargeSortConfiguration Configuration { private get; init; }
    public IFileWriter FileWriter { private get; init; }
    public ILogger<TestFileGenerator> Logger { private get; init; }

    public TestFileGenerator() : this(new LargeSortConfiguration())
    {
    }

    public TestFileGenerator(LargeSortConfiguration configuration, IFileWriter? fileWriter = null, ILogger<TestFileGenerator>? logger = null)
    {
        Configuration = configuration;
        FileWriter = fileWriter ?? new BufferedFileWriter(new CachedWordsLineGenerator());
        Logger = logger ?? LoggerCreator.CreateNone<TestFileGenerator>();
    }

    public void Generate(string outputPath, double targetFileSizeMb)
    {
        Generate(outputPath, FileSize.FromMegabytes(targetFileSizeMb));
    }

    public void Generate(string outputPath, FileSize targetFileSize)
    {
        ValidateInput(outputPath, targetFileSize);
        EnsureDirectoryExists(outputPath);

        var startTimestamp = Stopwatch.GetTimestamp();

        FileWriter.CreateFile(outputPath, targetFileSize);

        var generationTime = Stopwatch.GetElapsedTime(startTimestamp);
        Logger.LogInformation("File generation completed in {ElapsedTime}. File: {FilePath}, Size: {FileSize}",
            FormatElapsedTime(generationTime), outputPath, targetFileSize);
    }

    private void ValidateInput(string outputPath, FileSize targetFileSize)
    {
        ValidateOutputPath(outputPath);
        ValidateFileSize(targetFileSize, Configuration.MaxAllowedFileSize);
        ValidateAvailableDiskSpace(outputPath, targetFileSize, Configuration.MaxAllowedDiskConsumptionPercent);
    }
}
