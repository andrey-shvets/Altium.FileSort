using System.IO.Pipelines;
using Practice.FileSort.Abstractions;
using static Practice.FileSort.Tools.BinaryUtilities;
using static Practice.FileSort.Tools.FileSortUtilities;

namespace Practice.FileSort.FileSorting.SortingStrategies;

/// <summary>
/// External merge sort for files that exceed available memory.
/// </summary>
/// <remarks>
/// Splits the input into independently sorted chunks, then merges them in passes
/// until a single sorted output remains. Memory usage is proportional to the chunk size,
/// not the total file size, so arbitrarily large files can be processed.
/// </remarks>
public class ExternalMergeSorting : ISorting
{
    private const int MergeWayCount = 8;

    public long ChunkSizeBytes { get; init; }
    private string TempDirectory { get; init; }

    public ExternalMergeSorting(FileSize? chunkSize = null)
    {
        ChunkSizeBytes = (long)(chunkSize?.ValueInBytes ?? LargeSortConfiguration.DefaultChunkSize.ValueInBytes);
        TempDirectory = GenerateTempFolderPath();
    }

    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        Directory.CreateDirectory(TempDirectory);

        try
        {
            var tempChunkFiles = await SortAndWriteChunks(inputFilePath);
            RunMergeChunks(tempChunkFiles, outputFilePath, TempDirectory, MergeWayCount);
        }
        finally
        {
            TryDeleteDirectory(TempDirectory);
        }
    }

    private async Task<List<string>> SortAndWriteChunks(string inputFilePath)
    {
        var tempChunkFiles = new List<string>();
        var currentChunk = new List<ParsedLine>();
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
            var readResult = await pipeReader.ReadAsync();
            var buffer = readResult.Buffer;

            while (TryReadLine(ref buffer, readResult.IsCompleted, out var lineSequence))
            {
                if (lineSequence.IsEmpty)
                    continue;

                currentChunk.Add(ParsedLine.Parse(lineSequence));
                currentChunkSize += lineSequence.Length;

                if (currentChunkSize >= ChunkSizeBytes)
                {
                    tempChunkFiles.Add(SortAndWriteChunk(currentChunk, tempChunkFiles.Count, TempDirectory));
                    currentChunk.Clear();
                    currentChunkSize = 0;
                }
            }

            pipeReader.AdvanceTo(buffer.Start, buffer.End);

            if (readResult.IsCompleted)
                break;
        }

        await pipeReader.CompleteAsync();

        if (currentChunk.Count > 0)
            tempChunkFiles.Add(SortAndWriteChunk(currentChunk, tempChunkFiles.Count, TempDirectory));

        return tempChunkFiles;
    }
}
