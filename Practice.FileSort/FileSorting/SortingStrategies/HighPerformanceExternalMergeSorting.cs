using System.Buffers;
using System.IO.Pipelines;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Channels;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.Tools.FileSortUtilities;

namespace Practice.FileSort.FileSorting.SortingStrategies;

public class HighPerformanceExternalMergeSorting : ISorting
{
    private const long ChunkSize = 50 * 1024 * 1024;
    private const int MergeWayCount = 16;
    private const int MaxStringPartUtf8Bytes = 128 * 4;
    private const int EstimatedBytesPerLine = 80;

    private string TempDirectory { get; init; }
    private int ParallelChunks { get; init; }

    public HighPerformanceExternalMergeSorting(int? parallelChunks = null)
    {
        TempDirectory = GenerateTempFolderPath();
        ParallelChunks = parallelChunks ?? 3;
    }

    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        Directory.CreateDirectory(TempDirectory);

        try
        {
            var tempChunkFiles = await SortAndWriteChunksPipelined(inputFilePath);
            MergeChunks(tempChunkFiles, outputFilePath);
        }
        finally
        {
            TryDeleteDirectory(TempDirectory);
        }
    }

    private async Task<List<string>> SortAndWriteChunksPipelined(string inputFilePath)
    {
        var tempChunkFiles = new List<string>();

        var readChannel = Channel.CreateBounded<(int ChunkNumber, List<ParsedLine> Data)>(ParallelChunks);
        var sortChannel = Channel.CreateBounded<(int ChunkNumber, List<ParsedLine> SortedData)>(ParallelChunks);

        var readTask = ReadChunks(inputFilePath, readChannel);
        var sortTask = SortChunks(readChannel, sortChannel);
        var writeTask = WriteChunks(sortChannel, tempChunkFiles);

        await Task.WhenAll(readTask, sortTask, writeTask);

        return tempChunkFiles;
    }

    private async Task ReadChunks(string inputFilePath, Channel<(int ChunkNumber, List<ParsedLine> Data)> outputChannel)
    {
        try
        {
            var fileSize = new FileInfo(inputFilePath).Length;
            var estimatedLinesPerChunk = (int)(ChunkSize / EstimatedBytesPerLine);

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

                    currentChunk.Add(ParseLine(lineSequence));
                    currentChunkSize += lineSequence.Length;

                    if (currentChunkSize >= ChunkSize)
                    {
                        await outputChannel.Writer.WriteAsync((chunkNumber++, currentChunk));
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
                await outputChannel.Writer.WriteAsync((chunkNumber, currentChunk));

            outputChannel.Writer.Complete();
        }
        catch (Exception exception)
        {
            outputChannel.Writer.TryComplete(exception);
            throw;
        }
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

    private static async Task SortChunks(
        Channel<(int ChunkNumber, List<ParsedLine> Data)> inputChannel,
        Channel<(int ChunkNumber, List<ParsedLine> SortedData)> outputChannel)
    {
        try
        {
            await foreach (var (chunkNumber, chunkData) in inputChannel.Reader.ReadAllAsync())
            {
                var span = CollectionsMarshal.AsSpan(chunkData);
                MemoryExtensions.Sort(span, ParsedLineComparer.Instance);
                await outputChannel.Writer.WriteAsync((chunkNumber, chunkData));
            }

            outputChannel.Writer.Complete();
        }
        catch (Exception exception)
        {
            outputChannel.Writer.TryComplete(exception);
            throw;
        }
    }

    private async Task WriteChunks(
        Channel<(int ChunkNumber, List<ParsedLine> SortedData)> inputChannel,
        List<string> tempChunkFiles)
    {
        var tempChunkDict = new Dictionary<int, string>();

        await foreach (var (chunkNumber, sortedData) in inputChannel.Reader.ReadAllAsync())
        {
            var tempFilePath = Path.Combine(TempDirectory, $"chunk_{chunkNumber:D6}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.bin");
            tempChunkDict[chunkNumber] = tempFilePath;

            using var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20);
            using var writer = new BinaryWriter(fileStream, Encoding.UTF8, leaveOpen: false);

            var encodingBuffer = ArrayPool<byte>.Shared.Rent(MaxStringPartUtf8Bytes);

            try
            {
                var span = CollectionsMarshal.AsSpan(sortedData);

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
        }

        for (var i = 0; i < tempChunkDict.Count; i++)
            tempChunkFiles.Add(tempChunkDict[i]);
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

        var heap = new PriorityQueue<(long Number, string StringPart, int ReaderIndex), (long Number, string StringPart)>(
            readerCount,
            MergeEntryComparer.Instance);

        try
        {
            for (var i = 0; i < readerCount; i++)
            {
                if (TryReadNextLine(readers[i], lineBuffers[i], out var number, out var stringPart))
                    heap.Enqueue((number, stringPart, i), (number, stringPart));
            }

            using var fileStream = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20);
            using var writer = new BinaryWriter(fileStream, Encoding.UTF8, leaveOpen: false);

            while (heap.Count > 0)
            {
                var (number, stringPart, readerIndex) = heap.Dequeue();

                writer.Write(number);
                writer.Write(stringPart);

                if (TryReadNextLine(readers[readerIndex], lineBuffers[readerIndex], out var nextNumber, out var nextStringPart))
                    heap.Enqueue((nextNumber, nextStringPart, readerIndex), (nextNumber, nextStringPart));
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
