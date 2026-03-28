using System.Diagnostics;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies;
using Practice.FileSort.Logging;
using Microsoft.Extensions.Logging;
using static Practice.FileSort.Tools.FileSortUtilities;
using static Practice.FileSort.Tools.ValidationTools;

namespace Practice.FileSort.FileSorting;

public class FileSorter
{
    public LargeSortConfiguration Configuration { private get; init; }
    public ISorting SortingStrategy { private get; init; }
    public ILogger<FileSorter> Logger { private get; init; }

    public FileSorter(LargeSortConfiguration configuration, ISorting? sortingStrategy = null, ILogger<FileSorter>? logger = null)
    {
        Configuration = configuration;
        SortingStrategy = sortingStrategy ?? new MemoryAdaptiveSorting(chunkSize: Configuration.ChunkSize);
        Logger = logger ?? LoggerCreator.CreateNone<FileSorter>();
    }

    public async Task SortFile(string inputFilePath, string outputFilePath)
    {
        ValidateInputFilePath(inputFilePath);
        ValidateFileSize(inputFilePath, Configuration.MaxAllowedFileSize);

        ValidateOutputPath(outputFilePath);
        ValidateAvailableDiskSpace(inputFilePath, outputFilePath, Configuration.MaxAllowedDiskConsumptionPercent);

        EnsureDirectoryExists(outputFilePath);

        var startTimestamp = Stopwatch.GetTimestamp();

        await SortingStrategy.Sort(inputFilePath, outputFilePath);

        var elapsedTime = Stopwatch.GetElapsedTime(startTimestamp);
        Logger.LogInformation("File sorting completed in {ElapsedTime}. Input: {InputPath}, Output: {OutputPath}",
            FormatElapsedTime(elapsedTime), inputFilePath, outputFilePath);
    }
}
