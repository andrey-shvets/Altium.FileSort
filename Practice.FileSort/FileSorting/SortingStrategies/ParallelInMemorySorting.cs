using System.Text;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.FileSorting.SortingStrategies.ISorting;

namespace Practice.FileSort.FileSorting.SortingStrategies;

public class ParallelInMemorySorting : ISorting
{
    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        var lines = await ReadAndParseAllLines(inputFilePath);
        ParallelSortLinesInPlace(lines);
        await WriteAllLines(outputFilePath, lines);
    }

    private async Task<(long Number, string StringPart)[]> ReadAndParseAllLines(string inputFilePath)
    {
        var linesList = new List<(long, string)>();

        using var reader = new StreamReader(inputFilePath, Encoding.UTF8, true, BufferSize);
        long lineNumber = 0;

        while (await reader.ReadLineAsync() is { } currentLine)
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(currentLine))
                continue;

            var record = ParseLine(currentLine, lineNumber);
            linesList.Add(record);
        }

        return linesList.ToArray();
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

    private void ParallelSortLinesInPlace((long Number, string StringPart)[] lines)
    {
        if (lines.Length == 0)
            return;

        var comparer = new SortableLineComparer();

        if (lines.Length < 10000)
        {
            Array.Sort(lines, comparer);
            return;
        }

        var partitionCount = Environment.ProcessorCount;
        var partitionSize = (lines.Length + partitionCount - 1) / partitionCount;

        Parallel.For(0, partitionCount, partitionIndex =>
        {
            var start = partitionIndex * partitionSize;
            var end = Math.Min(start + partitionSize, lines.Length);

            if (start < end)
                Array.Sort(lines, start, end - start, comparer);
        });

        MergePartitions(lines, partitionSize, comparer);
    }

    private void MergePartitions((long Number, string StringPart)[] lines, int partitionSize, SortableLineComparer comparer)
    {
        var tempArray = new (long Number, string StringPart)[lines.Length];

        for (var mergeSize = partitionSize; mergeSize < lines.Length; mergeSize *= 2)
        {
            for (var start = 0; start < lines.Length; start += mergeSize * 2)
            {
                var mid = Math.Min(start + mergeSize, lines.Length);
                var end = Math.Min(start + mergeSize * 2, lines.Length);

                if (mid < end)
                    Merge(lines, start, mid, end, tempArray, comparer);
            }

            Array.Copy(tempArray, lines, lines.Length);
        }
    }

    private void Merge(
        (long Number, string StringPart)[] source,
        int start,
        int mid,
        int end,
        (long Number, string StringPart)[] temp,
        SortableLineComparer comparer)
    {
        var left = start;
        var right = mid;
        var tempIndex = start;

        while (left < mid && right < end)
        {
            if (comparer.Compare(source[left], source[right]) <= 0)
                temp[tempIndex++] = source[left++];
            else
                temp[tempIndex++] = source[right++];
        }

        while (left < mid)
            temp[tempIndex++] = source[left++];

        while (right < end)
            temp[tempIndex++] = source[right++];

        Array.Copy(temp, start, source, start, end - start);
    }

    private async Task WriteAllLines(string outputFilePath, (long Number, string StringPart)[] sortedLines)
    {
        using var writer = new StreamWriter(outputFilePath, false, Encoding.UTF8, BufferSize);

        foreach (var (number, stringPart) in sortedLines)
        {
            writer.Write(number);
            writer.Write(". ");
            writer.WriteLine(stringPart);
        }

        await writer.FlushAsync();
    }
}
