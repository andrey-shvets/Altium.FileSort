namespace Practice.FileSort.FileSorting.SortingStrategies;

public class SimpleSorting : ISorting
{
    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        var lines = await ReadAndParseAllLines(inputFilePath);
        var sortedLines = SortLines(lines);
        await WriteAllLines(outputFilePath, sortedLines);
    }

    private async Task<List<SortableLineRecord>> ReadAndParseAllLines(string inputFilePath)
    {
        var lines = new List<SortableLineRecord>();

        using var reader = new StreamReader(inputFilePath);
        string? currentLine;
        var lineNumber = 0;

        while ((currentLine = await reader.ReadLineAsync()) != null)
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(currentLine))
                continue;

            var record = ParseLine(currentLine, lineNumber);
            lines.Add(record);
        }

        return lines;
    }

    private SortableLineRecord ParseLine(string line, long lineNumber)
    {
        var dotIndex = line.IndexOf('.');

        if (dotIndex == -1)
            throw new FormatException($"Line {lineNumber}: No dot delimiter found. Expected format 'Number. String'. Got: '{line}'");

        var numberPart = line.Substring(0, dotIndex);

        if (!long.TryParse(numberPart, out var number))
            throw new FormatException($"Line {lineNumber}: '{numberPart}' is not a valid non-negative long integer. Got: '{line}'");

        if (number < 0)
            throw new FormatException($"Line {lineNumber}: Number must be non-negative. Got: {number}");

        if (dotIndex + 1 >= line.Length || line[dotIndex + 1] != ' ')
            throw new FormatException($"Line {lineNumber}: Expected space after dot. Got: '{line}'");

        var stringPart = line.Substring(dotIndex + 2);

        return new SortableLineRecord(number, stringPart, line);
    }

    private List<SortableLineRecord> SortLines(List<SortableLineRecord> lines)
    {
        return lines
            .OrderBy(r => r.StringPart, StringComparer.Ordinal)
            .ThenBy(r => r.Number)
            .ToList();
    }

    private async Task WriteAllLines(string outputFilePath, List<SortableLineRecord> sortedLines)
    {
        using var writer = new StreamWriter(outputFilePath);

        foreach (var record in sortedLines)
            await writer.WriteLineAsync(record.OriginalLine);
    }
}
