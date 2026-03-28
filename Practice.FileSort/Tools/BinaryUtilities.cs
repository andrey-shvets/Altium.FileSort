using System.Buffers;
using System.Runtime.InteropServices;
using System.Text;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;

namespace Practice.FileSort.Tools;

public static class BinaryUtilities
{
    public const int MaxStringPartUtf8Bytes = 128 * 4;
    public const int ReadBufferSize = 1 << 16;
    public const int WriteBufferSize = 1 << 18;
    public const int EstimatedBytesPerLine = 80;

    public static string SortAndWriteChunk(List<ParsedLine> chunk, int chunkNumber, string tempDirectory)
    {
        var span = CollectionsMarshal.AsSpan(chunk);
        MemoryExtensions.Sort(span, ParsedLineComparer.Instance);

        var tempFilePath = Path.Combine(tempDirectory, $"chunk_{chunkNumber:D6}.bin");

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

    public static void RunMergeChunks(List<string> tempChunkFiles, string outputFilePath, string tempDirectory, int mergeWayCount)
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
            var batchFiles = new List<string>(mergeWayCount);

            for (var i = 0; i < mergeWayCount && filesToMerge.Count > 0; i++)
                batchFiles.Add(filesToMerge.Dequeue());

            if (batchFiles.Count == 1)
            {
                filesToMerge.Enqueue(batchFiles[0]);
                continue;
            }

            var mergedFile = Path.Combine(tempDirectory, $"merged_{Guid.NewGuid():N}.bin");
            KWayMerge(batchFiles, mergedFile);

            foreach (var file in batchFiles)
                File.Delete(file);

            filesToMerge.Enqueue(mergedFile);
        }

        var finalFile = filesToMerge.Dequeue();
        ConvertBinaryToText(finalFile, outputFilePath);
        File.Delete(finalFile);
    }

    public static void KWayMerge(List<string> inputFiles, string outputFilePath)
    {
        var readerCount = inputFiles.Count;
        var readers = new BinaryReader[readerCount];
        var numbers = new long[readerCount];
        var stringParts = new string[readerCount];
        var exhausted = new bool[readerCount];
        var lineBuffers = new byte[readerCount][];

        for (var i = 0; i < readerCount; i++)
        {
            readers[i] = new BinaryReader(
                new FileStream(inputFiles[i], FileMode.Open, FileAccess.Read, FileShare.None, ReadBufferSize),
                Encoding.UTF8);
            lineBuffers[i] = new byte[MaxStringPartUtf8Bytes];

            if (!TryReadNextLine(readers[i], lineBuffers[i], out numbers[i], out stringParts[i]))
                exhausted[i] = true;
        }

        try
        {
            using var fileStream = new FileStream(outputFilePath, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20);
            using var writer = new BinaryWriter(fileStream, Encoding.UTF8, leaveOpen: false);

            while (true)
            {
                var minIndex = FindMinIndex(readerCount, numbers, stringParts, exhausted);

                if (minIndex == -1)
                    break;

                writer.Write(numbers[minIndex]);
                writer.Write(stringParts[minIndex]);

                if (!TryReadNextLine(readers[minIndex], lineBuffers[minIndex], out numbers[minIndex], out stringParts[minIndex]))
                    exhausted[minIndex] = true;
            }
        }
        finally
        {
            foreach (var reader in readers)
                reader.Dispose();
        }
    }

    private static int FindMinIndex(int readerCount, long[] numbers, string[] stringParts, bool[] exhausted)
    {
        var minIndex = -1;

        for (var i = 0; i < readerCount; i++)
        {
            if (exhausted[i])
                continue;

            if (minIndex == -1 || MergeEntryComparer.Instance.Compare(
                    (numbers[i], stringParts[i]),
                    (numbers[minIndex], stringParts[minIndex])) < 0)
                minIndex = i;
        }

        return minIndex;
    }

    public static bool TryReadNextLine(BinaryReader reader, byte[] buffer, out long number, out string stringPart)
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

    public static void ConvertBinaryToText(string binaryFilePath, string textFilePath)
    {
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
            var streamLength = stream.Length;

            while (stream.Position < streamLength)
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

    public static async Task<ParsedLine[]> ReadAllLines(string inputFilePath)
    {
        var linesList = new List<ParsedLine>();

        using var reader = new StreamReader(inputFilePath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, ReadBufferSize);

        while (await reader.ReadLineAsync() is { } currentLine)
        {
            if (!string.IsNullOrWhiteSpace(currentLine))
                linesList.Add(ParsedLine.Parse(currentLine));
        }

        return linesList.ToArray();
    }

    public static async Task WriteAllLines(string outputFilePath, ParsedLine[] sortedLines)
    {
        using var writer = new StreamWriter(outputFilePath, append: false, Encoding.UTF8, WriteBufferSize);

        foreach (var line in sortedLines)
            writer.WriteLine(line.Raw);

        await writer.FlushAsync();
    }
}
