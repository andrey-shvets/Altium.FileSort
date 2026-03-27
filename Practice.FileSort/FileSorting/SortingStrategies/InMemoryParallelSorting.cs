using System.Buffers;
using System.Text;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.FileSorting.SortingStrategies.ISorting;

namespace Practice.FileSort.FileSorting.SortingStrategies;

public class InMemoryParallelSorting : ISorting
{
    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        var lines = await ReadAndParseAllLines(inputFilePath);
        ParallelSortLinesInPlace(lines);
        await WriteAllLines(outputFilePath, lines);
    }

    private async Task<ParsedLine[]> ReadAndParseAllLines(string inputFilePath)
    {
        var linesList = new List<ParsedLine>();

        using var reader = new StreamReader(inputFilePath, Encoding.UTF8, true, BufferSize);

        while (await reader.ReadLineAsync() is { } currentLine)
        {
            if (string.IsNullOrWhiteSpace(currentLine))
                continue;

            var lineSequence = new ReadOnlySequence<byte>(Encoding.UTF8.GetBytes(currentLine));
            var record = ParseLine(lineSequence);
            linesList.Add(record);
        }

        return linesList.ToArray();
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

    private void ParallelSortLinesInPlace(ParsedLine[] lines)
    {
        if (lines.Length == 0)
            return;

        if (lines.Length < 10000)
        {
            Array.Sort(lines, ParsedLineComparer.Instance);
            return;
        }

        var partitionCount = Environment.ProcessorCount;
        var partitionSize = (lines.Length + partitionCount - 1) / partitionCount;

        Parallel.For(0, partitionCount, partitionIndex =>
        {
            var start = partitionIndex * partitionSize;
            var end = Math.Min(start + partitionSize, lines.Length);

            if (start < end)
                Array.Sort(lines, start, end - start, ParsedLineComparer.Instance);
        });

        MergePartitions(lines, partitionSize);
    }

    private void MergePartitions(ParsedLine[] lines, int partitionSize)
    {
        var tempArray = new ParsedLine[lines.Length];

        for (var mergeSize = partitionSize; mergeSize < lines.Length; mergeSize *= 2)
        {
            for (var start = 0; start < lines.Length; start += mergeSize * 2)
            {
                var mid = Math.Min(start + mergeSize, lines.Length);
                var end = Math.Min(start + mergeSize * 2, lines.Length);

                if (mid < end)
                    Merge(lines, start, mid, end, tempArray);
            }

            Array.Copy(tempArray, lines, lines.Length);
        }
    }

    private void Merge(
        ParsedLine[] source,
        int start,
        int mid,
        int end,
        ParsedLine[] temp)
    {
        var left = start;
        var right = mid;
        var tempIndex = start;

        while (left < mid && right < end)
        {
            if (ParsedLineComparer.Instance.Compare(source[left], source[right]) <= 0)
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

    private async Task WriteAllLines(string outputFilePath, ParsedLine[] sortedLines)
    {
        using var writer = new StreamWriter(outputFilePath, false, Encoding.UTF8, BufferSize);

        foreach (var parsedLine in sortedLines)
            writer.WriteLine(parsedLine.Raw);

        await writer.FlushAsync();
    }
}
