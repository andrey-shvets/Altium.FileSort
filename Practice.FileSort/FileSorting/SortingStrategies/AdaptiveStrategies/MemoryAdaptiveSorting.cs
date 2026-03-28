using Practice.FileSort.Abstractions;
using Practice.FileSort.Tools;

namespace Practice.FileSort.FileSorting.SortingStrategies;

/// <summary>
/// Selects a sorting strategy based on how the input file size compares to available physical memory.
/// </summary>
/// <remarks>
/// Queries available physical memory at sort time and compares it against the input file size,
/// applying a safety factor to account for the additional heap overhead of holding parsed line data.
/// When the file is estimated to fit safely in memory, the faster in-memory parallel sort is used.
/// Otherwise the external merge sort is used, which keeps memory usage bounded at the cost of
/// additional disk I/O.
/// </remarks>
public class MemoryAdaptiveSorting : ISorting
{
    private const double MaxAllowedSafetyFactor = 0.75;

    private double SafetyFactor { get; init; }
    private FileSize? ChunkSize { get; init; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MemoryAdaptiveSorting"/> class.
    /// Creates a new instance with optional safety factor and chunk size overrides.
    /// Values outside the valid safety factor range are clamped to the nearest boundary.
    /// </summary>
    public MemoryAdaptiveSorting(double? ramUsageSafetyFactor = null, FileSize? chunkSize = null)
    {
        var requestedFactor = ramUsageSafetyFactor ?? MaxAllowedSafetyFactor;
        SafetyFactor = Math.Clamp(requestedFactor, 0, MaxAllowedSafetyFactor);
        ChunkSize = chunkSize;
    }

    public Task Sort(string inputFilePath, string outputFilePath)
    {
        if (!File.Exists(inputFilePath))
            throw new FileNotFoundException($"Input file not found: '{inputFilePath}'", inputFilePath);

        var fileSize = new FileInfo(inputFilePath).Length;
        return SelectStrategy(fileSize).Sort(inputFilePath, outputFilePath);
    }

    private ISorting SelectStrategy(long fileSizeBytes)
    {
        var availableMemoryBytes = MemoryMonitor.GetAvailableFreeRam();
        var usableMemoryBytes = (long)(availableMemoryBytes * SafetyFactor);

        return fileSizeBytes < usableMemoryBytes
            ? new InMemoryParallelSorting()
            : new ConcurrentExternalMergeSorting(ChunkSize);
    }
}
