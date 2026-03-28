using System.Buffers;
using System.IO.Pipelines;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Channels;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.Tools.BinaryUtilities;
using static Practice.FileSort.Tools.FileSortUtilities;

namespace Practice.FileSort.FileSorting.SortingStrategies;

/// <summary>
/// External merge sort optimized for maximum throughput on large files using concurrent I/O and sorting.
/// </summary>
/// <remarks>
/// Runs reading, sorting, and writing as three overlapping stages so that disk I/O and CPU work
/// proceed simultaneously rather than sequentially. Uses a higher merge fanout than the standard
/// external sort, reducing the number of merge passes required for very large inputs.
/// The number of chunks in memory is limited: a stage waits when the next one is slower.
/// </remarks>
public class ConcurrentExternalMergeSorting : ISorting
{
    private const int MergeWayCount = 16;

    private long ChunkSizeBytes { get; init; }
    private string TempDirectory { get; init; }
    private int ParallelChunks { get; init; }

    public ConcurrentExternalMergeSorting(FileSize? chunkSize = null, int? parallelChunks = null)
    {
        ChunkSizeBytes = (long)(chunkSize?.ValueInBytes ?? LargeSortConfiguration.DefaultChunkSize.ValueInBytes);
        TempDirectory = GenerateTempFolderPath();
        ParallelChunks = parallelChunks ?? 3;
        ArgumentOutOfRangeException.ThrowIfLessThan(ParallelChunks, 1, nameof(parallelChunks));
    }

    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        Directory.CreateDirectory(TempDirectory);

        try
        {
            var tempChunkFiles = await SortAndWriteChunksConcurrently(inputFilePath);
            RunMergeChunks(tempChunkFiles, outputFilePath, TempDirectory, MergeWayCount);
        }
        finally
        {
            TryDeleteDirectory(TempDirectory);
        }
    }

    private async Task<List<string>> SortAndWriteChunksConcurrently(string inputFilePath)
    {
        var tempChunkFiles = new List<string>();

        var readChannel = Channel.CreateBounded<(int ChunkNumber, List<ParsedLine> Data)>(ParallelChunks);
        var sortChannel = Channel.CreateBounded<(int ChunkNumber, List<ParsedLine> SortedData)>(ParallelChunks);

        using var cancellation = new CancellationTokenSource();

        var readTask = CancelOthersOnError(() => ReadChunks(inputFilePath, readChannel, cancellation.Token), cancellation);
        var sortTask = SortChunks(readChannel, sortChannel, cancellation);
        var writeTask = CancelOthersOnError(() => WriteChunks(sortChannel, tempChunkFiles, cancellation.Token), cancellation);

        // Throws the original error: errors take precedence over the cancellations that they cause.
        await Task.WhenAll(readTask, sortTask, writeTask);

        return tempChunkFiles;
    }

    /// <summary>
    /// Without the cancellation, the other stages would wait forever for a stage that has failed.
    /// </summary>
    private static async Task CancelOthersOnError(Func<Task> stage, CancellationTokenSource cancellation)
    {
        try
        {
            await stage();
        }
        catch
        {
            await cancellation.CancelAsync();
            throw;
        }
    }

    private async Task ReadChunks(
        string inputFilePath,
        Channel<(int ChunkNumber, List<ParsedLine> Data)> outputChannel,
        CancellationToken cancellationToken)
    {
        var estimatedLinesPerChunk = (int)(ChunkSizeBytes / EstimatedBytesPerLine);
        var chunkNumber = 0;
        var currentChunk = new List<ParsedLine>(estimatedLinesPerChunk);
        long currentChunkSize = 0;

        await using var fileStream = new FileStream(
            inputFilePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            1 << 16,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        var pipeReader = PipeReader.Create(fileStream);

        while (true)
        {
            var readResult = await pipeReader.ReadAsync(cancellationToken);
            var buffer = readResult.Buffer;

            while (TryReadLine(ref buffer, readResult.IsCompleted, out var lineSequence))
            {
                if (lineSequence.IsEmpty)
                    continue;

                currentChunk.Add(ParsedLine.Parse(lineSequence));
                currentChunkSize += lineSequence.Length;

                if (currentChunkSize >= ChunkSizeBytes)
                {
                    await outputChannel.Writer.WriteAsync((chunkNumber++, currentChunk), cancellationToken);
                    currentChunk = new List<ParsedLine>(estimatedLinesPerChunk);
                    currentChunkSize = 0;
                }
            }

            pipeReader.AdvanceTo(buffer.Start, buffer.End);

            if (readResult.IsCompleted)
                break;
        }

        await pipeReader.CompleteAsync();

        if (currentChunk.Count > 0)
            await outputChannel.Writer.WriteAsync((chunkNumber, currentChunk), cancellationToken);

        outputChannel.Writer.Complete();
    }

    private async Task SortChunks(
        Channel<(int ChunkNumber, List<ParsedLine> Data)> inputChannel,
        Channel<(int ChunkNumber, List<ParsedLine> SortedData)> outputChannel,
        CancellationTokenSource cancellation)
    {
        var workers = Enumerable.Range(0, ParallelChunks)
            .Select(_ => CancelOthersOnError(() => Task.Run(SortChunksFromChannel), cancellation));

        await Task.WhenAll(workers);
        outputChannel.Writer.Complete();

        async Task SortChunksFromChannel()
        {
            await foreach (var (chunkNumber, chunk) in inputChannel.Reader.ReadAllAsync(cancellation.Token))
            {
                SortChunk(chunk);
                await outputChannel.Writer.WriteAsync((chunkNumber, chunk), cancellation.Token);
            }
        }
    }

    private async Task WriteChunks(
        Channel<(int ChunkNumber, List<ParsedLine> SortedData)> inputChannel,
        List<string> tempChunkFiles,
        CancellationToken cancellationToken)
    {
        await foreach (var (chunkNumber, sortedData) in inputChannel.Reader.ReadAllAsync(cancellationToken))
            tempChunkFiles.Add(WriteChunk(chunkNumber, sortedData));
    }

    /// <summary>
    /// Sorts one chunk in place. Tests replace it to observe or break the sorting stage.
    /// </summary>
    internal virtual void SortChunk(List<ParsedLine> chunk)
        => MemoryExtensions.Sort(CollectionsMarshal.AsSpan(chunk), ParsedLineComparer.Instance);

    /// <summary>
    /// Writes one sorted chunk to a temporary file and returns its path. Tests replace it to observe or break the writing stage.
    /// </summary>
    internal virtual string WriteChunk(int chunkNumber, List<ParsedLine> sortedChunk)
    {
        var tempFilePath = Path.Combine(TempDirectory, $"chunk_{chunkNumber:D6}.bin");

        using var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20);
        using var writer = new BinaryWriter(fileStream, Encoding.UTF8, leaveOpen: false);

        var encodingBuffer = ArrayPool<byte>.Shared.Rent(MaxStringPartUtf8Bytes);

        try
        {
            foreach (ref readonly var line in CollectionsMarshal.AsSpan(sortedChunk))
            {
                var stringPartSpan = line.Raw.AsSpan(line.StringPartOffset);
                var byteCount = Encoding.UTF8.GetBytes(stringPartSpan, encodingBuffer);

                writer.Write(line.Number);
                writer.Write7BitEncodedInt(byteCount);
                writer.Write(encodingBuffer, 0, byteCount);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(encodingBuffer);
        }

        return tempFilePath;
    }
}
