using System.Buffers;
using System.Text;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.FileSorting.SortingStrategies.ISorting;

namespace Practice.FileSort.FileSorting.SortingStrategies;

public class InMemorySorting : ISorting
{
    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        var lines = await ReadAndParseAllLines(inputFilePath);
        Array.Sort(lines, ParsedLineComparer.Instance);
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

    private async Task WriteAllLines(string outputFilePath, ParsedLine[] sortedLines)
    {
        using var writer = new StreamWriter(outputFilePath, false, Encoding.UTF8, BufferSize);

        foreach (var parsedLine in sortedLines)
            writer.WriteLine(parsedLine.Raw);

        await writer.FlushAsync();
    }
}
