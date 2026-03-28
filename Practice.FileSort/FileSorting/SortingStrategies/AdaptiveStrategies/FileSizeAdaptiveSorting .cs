using Practice.FileSort.Abstractions;

namespace Practice.FileSort.FileSorting.SortingStrategies;

/// <summary>
/// Selects a sorting strategy based on input file size.
/// </summary>
/// <remarks>
/// Files below the configured threshold are sorted entirely in memory.
/// Files at or above the threshold are sorted using an external merge strategy.
/// </remarks>
public class FileSizeAdaptiveSorting : ISorting
{
    private static FileSize DefaultFileSizeThreshold { get; } = 1.Gb();

    private FileSize FileSizeThreshold { get; init; }
    private FileSize? ChunkSize { get; init; }

    public FileSizeAdaptiveSorting(double fileSizeThreshold, FileSize? chunkSize = null)
        : this(FileSize.FromMegabytes(fileSizeThreshold), chunkSize)
    { }

    public FileSizeAdaptiveSorting(FileSize? fileSizeThreshold = null, FileSize? chunkSize = null)
    {
        FileSizeThreshold = fileSizeThreshold ?? DefaultFileSizeThreshold;
        ChunkSize = chunkSize;
    }

    public Task Sort(string inputFilePath, string outputFilePath)
    {
        if (!File.Exists(inputFilePath))
            throw new FileNotFoundException($"Input file not found: '{inputFilePath}'", inputFilePath);

        var fileSize = new FileInfo(inputFilePath).Length;
        return SelectStrategy(fileSize).Sort(inputFilePath, outputFilePath);
    }

    private ISorting SelectStrategy(long fileSizeBytes) =>
        fileSizeBytes < FileSizeThreshold.ValueInBytes
            ? new InMemoryParallelSorting()
            : new ConcurrentExternalMergeSorting(ChunkSize);
}
