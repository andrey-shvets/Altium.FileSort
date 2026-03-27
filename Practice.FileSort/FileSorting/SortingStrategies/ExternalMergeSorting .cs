using System.Buffers;
using System.IO.Pipelines;
using System.Runtime.InteropServices;
using System.Text;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.Tools.FileSortUtilities;

namespace Practice.FileSort.FileSorting.SortingStrategies;

public class ExternalMergeSorting : ISorting
{
    private const long ChunkSize = 50 * 1024 * 1024;
    private const int MergeWayCount = 8;
    private const int MaxStringPartUtf8Bytes = 128 * 4;

    private string TempDirectory { get; init; }

    public ExternalMergeSorting()
    {
        TempDirectory = GenerateTempFolderPath();
    }

    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        Directory.CreateDirectory(TempDirectory);

        try
        {
            var tempChunkFiles = await SortAndWriteChunks(inputFilePath);
            await MergeChunks(tempChunkFiles, outputFilePath);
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
        var estimatedLinesPerChunk = (int)(ChunkSize / 80);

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
                    var tempFile = SortAndWriteChunk(currentChunk, chunkNumber++, TempDirectory);
                    tempChunkFiles.Add(tempFile);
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
        {
            var tempFile = SortAndWriteChunk(currentChunk, chunkNumber, TempDirectory);
            tempChunkFiles.Add(tempFile);
        }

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

    private static string SortAndWriteChunk(List<ParsedLine> chunk, int chunkNumber, string tempDirectory)
    {
        var span = CollectionsMarshal.AsSpan(chunk);
        MemoryExtensions.Sort(span, ParsedLineComparer.Instance);

        var tempFilePath = Path.Combine(tempDirectory, $"chunk_{chunkNumber:D6}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.bin");

        using var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20);
        using var writer = new BinaryWriter(fileStream, Encoding.UTF8, leaveOpen: false);

        var encodingBuffer = ArrayPool<byte>.Shared.Rent(MaxStringPartUtf8Bytes);

        try
        {
            foreach (ref readonly var line in span)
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

    private async Task MergeChunks(List<string> tempChunkFiles, string outputFilePath)
    {
        if (tempChunkFiles.Count == 0)
        {
            File.WriteAllText(outputFilePath, string.Empty);
            return;
        }

        if (tempChunkFiles.Count == 1)
        {
            ConvertBinaryToText(tempChunkFiles[0], outputFilePath);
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

            var mergedFile = Path.Combine(TempDirectory, $"merged_{Guid.NewGuid():N}.bin");
            KWayMerge(batchFiles, mergedFile);

            foreach (var file in batchFiles)
                File.Delete(file);

            filesToMerge.Enqueue(mergedFile);
        }

        var finalFile = filesToMerge.Dequeue();
        ConvertBinaryToText(finalFile, outputFilePath);
        File.Delete(finalFile);

        await Task.CompletedTask;
    }

    private void KWayMerge(List<string> inputFiles, string outputFilePath)
    {
        var readerCount = inputFiles.Count;
        var readers = new BinaryReader[readerCount];
        var lineBuffers = new byte[readerCount][];

        for (var i = 0; i < readerCount; i++)
        {
            readers[i] = new BinaryReader(
                new FileStream(inputFiles[i], FileMode.Open, FileAccess.Read, FileShare.None, 1 << 16),
                Encoding.UTF8);
            lineBuffers[i] = new byte[MaxStringPartUtf8Bytes];
        }

        var queue = new PriorityQueue<(long Number, string StringPart, int ReaderIndex), (long Number, string StringPart)>(
            readerCount,
            MergeEntryComparer.Instance);

        try
        {
            for (var i = 0; i < readerCount; i++)
            {
                if (TryReadNextLine(readers[i], lineBuffers[i], out var number, out var stringPart))
                    queue.Enqueue((number, stringPart, i), (number, stringPart));
            }

            using var fileStream = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20);
            using var writer = new BinaryWriter(fileStream, Encoding.UTF8, leaveOpen: false);

            while (queue.Count > 0)
            {
                var (number, stringPart, readerIndex) = queue.Dequeue();

                writer.Write(number);
                writer.Write(stringPart);

                if (TryReadNextLine(readers[readerIndex], lineBuffers[readerIndex], out var nextNumber, out var nextStringPart))
                    queue.Enqueue((nextNumber, nextStringPart, readerIndex), (nextNumber, nextStringPart));
            }
        }
        finally
        {
            foreach (var reader in readers)
                reader.Dispose();
        }
    }

    private static bool TryReadNextLine(BinaryReader reader, byte[] buffer, out long number, out string stringPart)
    {
        if (reader.BaseStream.Position >= reader.BaseStream.Length)
        {
            number = 0;
            stringPart = string.Empty;
            return false;
        }

        number = reader.ReadInt64();
        var byteCount = reader.Read7BitEncodedInt();
        reader.Read(buffer, 0, byteCount);
        stringPart = Encoding.UTF8.GetString(buffer, 0, byteCount);

        return true;
    }

    private static void ConvertBinaryToText(string binaryFilePath, string textFilePath)
    {
        const int ReadBufferSize = 1 << 16;
        const int WriteBufferSize = 1 << 18;

        using var reader = new BinaryReader(
            new FileStream(binaryFilePath, FileMode.Open, FileAccess.Read, FileShare.None, ReadBufferSize),
            Encoding.UTF8,
            leaveOpen: false);

        using var writer = new StreamWriter(
            new FileStream(textFilePath, FileMode.Create, FileAccess.Write, FileShare.None, WriteBufferSize),
            Encoding.UTF8,
            WriteBufferSize,
            leaveOpen: false);

        writer.NewLine = "\n";

        var byteBuffer = ArrayPool<byte>.Shared.Rent(MaxStringPartUtf8Bytes);
        var charBuffer = ArrayPool<char>.Shared.Rent(MaxStringPartUtf8Bytes);

        try
        {
            var stream = reader.BaseStream;
            var length = stream.Length;

            while (stream.Position < length)
            {
                var number = reader.ReadInt64();
                var byteCount = reader.Read7BitEncodedInt();
                reader.Read(byteBuffer, 0, byteCount);

                var charCount = Encoding.UTF8.GetChars(byteBuffer, 0, byteCount, charBuffer, 0);

                writer.Write(number);
                writer.Write(". ");
                writer.WriteLine(charBuffer, 0, charCount);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(byteBuffer);
            ArrayPool<char>.Shared.Return(charBuffer);
        }
    }
}
