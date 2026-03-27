using System.Text;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.FileSorting.SortingStrategies.ISorting;

namespace Practice.FileSort.FileSorting.SortingStrategies;

public class InMemorySorting : ISorting
{
    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        var lines = await ReadAndParseAllLines(inputFilePath);
        SortLinesInPlace(lines);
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

    private void SortLinesInPlace((long Number, string StringPart)[] lines)
    {
        Array.Sort(lines, new SortableLineComparer());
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
