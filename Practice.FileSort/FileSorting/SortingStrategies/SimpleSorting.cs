using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;

namespace Practice.FileSort.FileSorting.SortingStrategies;

public class SimpleSorting : ISorting
{
    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        var lines = await ReadAndParseAllLines(inputFilePath);
        var sortedLines = SortLines(lines);
        await WriteAllLines(outputFilePath, sortedLines);
    }

    private async Task<List<ParsedLine>> ReadAndParseAllLines(string inputFilePath)
    {
        var lines = new List<ParsedLine>();

        using var reader = new StreamReader(inputFilePath);
        string? currentLine;
        var lineNumber = 0;

        while ((currentLine = await reader.ReadLineAsync()) != null)
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(currentLine))
                continue;

            var parseLine = ParseLine(currentLine);
            lines.Add(parseLine);
        }

        return lines;
    }

    private ParsedLine ParseLine(string line)
    {
        var dotIndex = line.IndexOf('.');
        var numberPart = line.Substring(0, dotIndex);
        var number = long.Parse(numberPart);

        return new ParsedLine(number, line, dotIndex + 2);
    }

    private List<ParsedLine> SortLines(List<ParsedLine> lines)
    {
        return lines
            .OrderBy(r => r, ParsedLineComparer.Instance)
            .ToList();
    }

    private async Task WriteAllLines(string outputFilePath, List<ParsedLine> sortedLines)
    {
        using var writer = new StreamWriter(outputFilePath);

        foreach (var parsedLine in sortedLines)
            await writer.WriteLineAsync(parsedLine.Raw);
    }
}
