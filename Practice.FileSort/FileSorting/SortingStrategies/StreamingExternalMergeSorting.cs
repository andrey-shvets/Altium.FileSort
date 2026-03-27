using System.Text;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.FileSorting.SortingStrategies.ISorting;

namespace Practice.FileSort.FileSorting.SortingStrategies;

public class StreamingExternalMergeSorting : ISorting
{
    private const long ChunkSize = 50 * 1024 * 1024;
    private const int MergeWayCount = 8;

    private readonly string tempDirectory;

    public StreamingExternalMergeSorting(string? tempDirectory = null)
    {
        this.tempDirectory = tempDirectory ?? Path.Combine(Path.GetTempPath(), $"ExternalSort_{Guid.NewGuid()}");
    }

    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        Directory.CreateDirectory(tempDirectory);

        try
        {
            var tempChunkFiles = await SortAndWriteChunks(inputFilePath);
            await MergeChunks(tempChunkFiles, outputFilePath);
        }
        finally
        {
            CleanUpTempDirectory();
        }
    }

    private async Task<List<string>> SortAndWriteChunks(string inputFilePath)
    {
        var tempChunkFiles = new List<string>();
        var chunkNumber = 0;

        var currentChunk = new List<(long Number, string StringPart)>();
        long currentChunkSize = 0;

        using var reader = new StreamReader(inputFilePath, Encoding.UTF8, true, BufferSize);
        string? currentLine;
        long lineNumber = 0;

        while ((currentLine = await reader.ReadLineAsync()) != null)
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(currentLine))
                continue;

            var record = ParseLine(currentLine, lineNumber);
            currentChunk.Add(record);
            currentChunkSize += currentLine.Length;

            if (currentChunkSize >= ChunkSize)
            {
                var tempFile = await SortAndWriteChunk(currentChunk, chunkNumber++);
                tempChunkFiles.Add(tempFile);
                currentChunk.Clear();
                currentChunkSize = 0;
            }
        }

        if (currentChunk.Count > 0)
        {
            var tempFile = await SortAndWriteChunk(currentChunk, chunkNumber);
            tempChunkFiles.Add(tempFile);
        }

        return tempChunkFiles;
    }

    private async Task<string> SortAndWriteChunk(List<(long Number, string StringPart)> chunk, int chunkNumber)
    {
        var array = chunk.ToArray();
        Array.Sort(array, new SortableLineComparer());

        var tempFilePath = Path.Combine(tempDirectory, $"chunk_{chunkNumber:D6}.tmp");

        using var writer = new StreamWriter(tempFilePath, false, Encoding.UTF8, BufferSize);

        foreach (var (number, stringPart) in array)
        {
            writer.Write(number);
            writer.Write(". ");
            writer.WriteLine(stringPart);
        }

        await writer.FlushAsync();

        return tempFilePath;
    }

    private async Task MergeChunks(List<string> tempChunkFiles, string outputFilePath)
    {
        if (tempChunkFiles.Count == 0)
        {
            File.WriteAllText(outputFilePath, "");
            return;
        }

        if (tempChunkFiles.Count == 1)
        {
            File.Copy(tempChunkFiles[0], outputFilePath, true);
            return;
        }

        var filesToMerge = new Queue<string>(tempChunkFiles);

        while (filesToMerge.Count > 1)
        {
            var batchFiles = new List<string>();

            for (int i = 0; i < MergeWayCount && filesToMerge.Count > 0; i++)
                batchFiles.Add(filesToMerge.Dequeue());

            if (batchFiles.Count == 1)
            {
                filesToMerge.Enqueue(batchFiles[0]);
                continue;
            }

            var mergedFile = Path.Combine(tempDirectory, $"merged_{Guid.NewGuid():N}.tmp");
            await KWayMerge(batchFiles, mergedFile);

            foreach (var file in batchFiles)
            {
                File.Delete(file);
            }

            filesToMerge.Enqueue(mergedFile);
        }

        var finalFile = filesToMerge.Dequeue();
        File.Copy(finalFile, outputFilePath, true);
        File.Delete(finalFile);
    }

    private async Task KWayMerge(List<string> inputFiles, string outputFilePath)
    {
        var readers = new List<StreamReader>();
        var currentLines = new List<(long Number, string StringPart, int FileIndex)?>();

        try
        {
            foreach (var file in inputFiles)
            {
                var reader = new StreamReader(file, Encoding.UTF8, true, BufferSize);
                readers.Add(reader);
                currentLines.Add(null);
            }

            for (var i = 0; i < readers.Count; i++)
                await ReadNextLine(readers[i], i, currentLines);

            using var writer = new StreamWriter(outputFilePath, false, Encoding.UTF8, BufferSize);

            var comparer = new SortableLineComparer();

            while (true)
            {
                var minIndex = -1;

                for (var i = 0; i < currentLines.Count; i++)
                {
                    if (currentLines[i] == null)
                        continue;

                    if (minIndex == -1 || comparer.Compare(currentLines[i].Value.GetTuple(), currentLines[minIndex].Value.GetTuple()) < 0)
                    {
                        minIndex = i;
                    }
                }

                if (minIndex == -1)
                    break;

                var (number, stringPart, _) = currentLines[minIndex].Value;
                writer.Write(number);
                writer.Write(". ");
                writer.WriteLine(stringPart);

                await ReadNextLine(readers[minIndex], minIndex, currentLines);
            }

            await writer.FlushAsync();
        }
        finally
        {
            foreach (var reader in readers)
            {
                reader.Dispose();
            }
        }
    }

    private async Task ReadNextLine(StreamReader reader, int fileIndex, List<(long Number, string StringPart, int FileIndex)?> currentLines)
    {
        var line = await reader.ReadLineAsync();

        if (line == null || string.IsNullOrWhiteSpace(line))
        {
            currentLines[fileIndex] = null;
            return;
        }

        var record = ParseLine(line, 0);
        currentLines[fileIndex] = (record.Number, record.StringPart, fileIndex);
    }

    private (long Number, string StringPart) ParseLine(string line, long lineNumber)
    {
        var dotIndex = line.IndexOf('.');

        if (dotIndex == -1)
            throw new FormatException($"Line {lineNumber}: No dot delimiter found. Expected format 'Number. String'. Got: '{line}'");

        var numberPart = line.AsSpan(0, dotIndex);

        if (!long.TryParse(numberPart, out var number))
            throw new FormatException($"Line {lineNumber}: '{numberPart}' is not a valid non-negative long integer. Got: '{line}'");

        if (number < 0)
            throw new FormatException($"Line {lineNumber}: Number must be non-negative. Got: {number}");

        if (dotIndex + 1 >= line.Length || line[dotIndex + 1] != ' ')
            throw new FormatException($"Line {lineNumber}: Expected space after dot. Got: '{line}'");

        var stringPart = line.Substring(dotIndex + 2);

        return (number, stringPart);
    }

    private void CleanUpTempDirectory()
    {
        try
        {
            if (Directory.Exists(tempDirectory))
                Directory.Delete(tempDirectory, true);
        }
        catch
        {
        }
    }
}

internal static class TupleExtensions
{
    public static (long Number, string StringPart) GetTuple(this (long Number, string StringPart, int FileIndex) value)
    {
        return (value.Number, value.StringPart);
    }
}
