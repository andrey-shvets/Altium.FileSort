using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;

namespace Practice.FileSort.FileSorting.SortingStrategies;

/// <summary>
/// Baseline in-memory sort.
/// </summary>
/// <remarks>
/// Loads all lines into memory, sorts using deferred LINQ ordering, then writes the result.
/// </remarks>
public class SimpleSorting : ISorting
{
    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        var lines = await ReadAndParseAllLines(inputFilePath);
        var sortedLines = lines.OrderBy(line => line, ParsedLineComparer.Instance);

        await WriteAllLines(outputFilePath, sortedLines);
    }

    private static async Task<List<ParsedLine>> ReadAndParseAllLines(string inputFilePath)
    {
        var lines = new List<ParsedLine>();

        using var reader = new StreamReader(inputFilePath);

        while (await reader.ReadLineAsync() is { } currentLine)
        {
            if (string.IsNullOrWhiteSpace(currentLine))
                continue;

            lines.Add(ParsedLine.Parse(currentLine));
        }

        return lines;
    }

    private static async Task WriteAllLines(string outputFilePath, IEnumerable<ParsedLine> sortedLines)
    {
        using var writer = new StreamWriter(outputFilePath);

        foreach (var line in sortedLines)
            await writer.WriteLineAsync(line.Raw);
    }
}
