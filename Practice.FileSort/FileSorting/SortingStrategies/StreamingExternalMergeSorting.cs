using System.Buffers;
using System.IO.Pipelines;
using System.Runtime.InteropServices;
using System.Text;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.FileSorting.SortingStrategies.ISorting;
using static Practice.FileSort.Tools.FileSortUtilities;

namespace Practice.FileSort.FileSorting.SortingStrategies;

public class StreamingExternalMergeSorting : ISorting
{
    private const long ChunkSize = 50 * 1024 * 1024;
    private const int MergeWayCount = 8;
    private const int EstimatedBytesPerLine = 80;

    private string TempDirectory { get; }

    public StreamingExternalMergeSorting()
    {
        TempDirectory = GenerateTempFolderPath();
    }

    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        Directory.CreateDirectory(TempDirectory);

        try
        {
            var tempChunkFiles = await SortAndWriteChunks(inputFilePath);
            MergeChunks(tempChunkFiles, outputFilePath);
        }
        finally
        {
            TryDeleteDirectory(TempDirectory);
        }
    }

    private async Task<List<string>> SortAndWriteChunks(string inputFilePath)
    {
        var fileSize = new FileInfo(inputFilePath).Length;
        var estimatedChunkCount = (int)Math.Max(1, fileSize / ChunkSize + 1);
        var estimatedLinesPerChunk = (int)(ChunkSize / EstimatedBytesPerLine);

        var tempChunkFiles = new List<string>(estimatedChunkCount);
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
            var readResult = await pipeReader.ReadAsync();
            var buffer = readResult.Buffer;

            while (TryReadLine(ref buffer, readResult.IsCompleted, out var lineSequence))
            {
                if (lineSequence.IsEmpty)
                    continue;

                var parsedLine = ParseLine(lineSequence);
                currentChunk.Add(parsedLine);
                currentChunkSize += lineSequence.Length;

                if (currentChunkSize >= ChunkSize)
                {
                    tempChunkFiles.Add(SortAndWriteChunk(currentChunk, chunkNumber++));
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
            tempChunkFiles.Add(SortAndWriteChunk(currentChunk, chunkNumber));

        return tempChunkFiles;
    }

    private static bool TryReadLine(ref ReadOnlySequence<byte> buffer, bool isFinalBuffer, out ReadOnlySequence<byte> line)
    {
        var reader = new SequenceReader<byte>(buffer);

        if (reader.TryReadTo(out line, (byte)'\n', advancePastDelimiter: true))
        {
            buffer = buffer.Slice(reader.Position);
        }
        else if (isFinalBuffer && !buffer.IsEmpty)
        {
            line = buffer;
            buffer = buffer.Slice(buffer.End);
        }
        else
        {
            line = default;
            return false;
        }

        if (!line.IsEmpty && line.Slice(line.Length - 1).FirstSpan[0] == (byte)'\r')
            line = line.Slice(0, line.Length - 1);

        return true;
    }

    private static ParsedLine ParseLine(ReadOnlySequence<byte> lineSequence)
    {
        var length = (int)lineSequence.Length;
        var rentedBytes = ArrayPool<byte>.Shared.Rent(length);

        try
        {
            lineSequence.CopyTo(rentedBytes);
            var raw = Encoding.UTF8.GetString(rentedBytes, 0, length);
            var dotIndex = raw.IndexOf('.');
            var number = long.Parse(raw.AsSpan(0, dotIndex));
            return new ParsedLine(number, raw, dotIndex + 2);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rentedBytes);
        }
    }

    private string SortAndWriteChunk(List<ParsedLine> chunk, int chunkNumber)
    {
        var span = CollectionsMarshal.AsSpan(chunk);
        MemoryExtensions.Sort(span, ParsedLineComparer.Instance);

        var tempFilePath = Path.Combine(TempDirectory, $"chunk_{chunkNumber:D6}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.tmp");

        using var writer = new StreamWriter(tempFilePath, append: false, Encoding.UTF8, BufferSize);

        foreach (ref readonly var line in span)
            writer.WriteLine(line.Raw);

        writer.Flush();

        return tempFilePath;
    }

    private void MergeChunks(List<string> tempChunkFiles, string outputFilePath)
    {
        if (tempChunkFiles.Count == 0)
        {
            File.WriteAllText(outputFilePath, string.Empty);
            return;
        }

        if (tempChunkFiles.Count == 1)
        {
            File.Copy(tempChunkFiles[0], outputFilePath, overwrite: true);
            return;
        }

        var filesToMerge = new Queue<string>(tempChunkFiles);

        while (filesToMerge.Count > 1)
        {
            var batchFiles = new List<string>(MergeWayCount);

            for (var i = 0; i < MergeWayCount && filesToMerge.Count > 0; i++)
                batchFiles.Add(filesToMerge.Dequeue());

            if (batchFiles.Count == 1)
            {
                filesToMerge.Enqueue(batchFiles[0]);
                continue;
            }

            var mergedFile = Path.Combine(TempDirectory, $"merged_{Guid.NewGuid():N}.tmp");
            KWayMerge(batchFiles, mergedFile);

            foreach (var file in batchFiles)
                File.Delete(file);

            filesToMerge.Enqueue(mergedFile);
        }

        var finalFile = filesToMerge.Dequeue();
        File.Copy(finalFile, outputFilePath, overwrite: true);
        File.Delete(finalFile);
    }

    private void KWayMerge(List<string> inputFiles, string outputFilePath)
    {
        var readerCount = inputFiles.Count;
        var readers = new StreamReader[readerCount];

        for (var i = 0; i < readerCount; i++)
            readers[i] = new StreamReader(inputFiles[i], Encoding.UTF8, detectEncodingFromByteOrderMarks: false, BufferSize);

        var queue = new PriorityQueue<(long Number, string StringPart, int ReaderIndex, string Raw), (long Number, string StringPart)>(
            readerCount,
            MergeEntryComparer.Instance);

        try
        {
            for (var i = 0; i < readerCount; i++)
            {
                if (TryReadNextLine(readers[i], out var number, out var stringPart, out var raw))
                    queue.Enqueue((number, stringPart, i, raw), (number, stringPart));
            }

            using var writer = new StreamWriter(outputFilePath, append: false, Encoding.UTF8, BufferSize);

            while (queue.Count > 0)
            {
                var (_, _, readerIndex, raw) = queue.Dequeue();

                writer.WriteLine(raw);

                if (TryReadNextLine(readers[readerIndex], out var nextNumber, out var nextStringPart, out var nextRaw))
                    queue.Enqueue((nextNumber, nextStringPart, readerIndex, nextRaw), (nextNumber, nextStringPart));
            }

            writer.Flush();
        }
        finally
        {
            foreach (var reader in readers)
                reader.Dispose();
        }
    }

    private static bool TryReadNextLine(StreamReader reader, out long number, out string stringPart, out string raw)
    {
        raw = reader.ReadLine()!;

        if (raw is null)
        {
            number = 0;
            stringPart = string.Empty;
            return false;
        }

        var dotIndex = raw.IndexOf('.');
        number = long.Parse(raw.AsSpan(0, dotIndex));
        stringPart = raw.Substring(dotIndex + 2);
        return true;
    }
}
