using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting;
using static Practice.FileSort.Tests.SharedTestData;

namespace Practice.FileSort.Tests.Tools;

public static class CustomAssertions
{
    public static async Task AssertFileSizeIsCorrect(string filePath, float targetSizeMb)
        => await AssertFileSizeIsCorrect(filePath, FileSize.FromMegabytes(targetSizeMb));

    public static async Task AssertFileSizeIsCorrect(string filePath, FileSize targetSize)
    {
        var fileInfo = new FileInfo(filePath);
        var actualSize = new FileSize(fileInfo.Length, FileSizeUnit.Bytes);
        var lowerBound = new FileSize(targetSize.Value * 0.95f, targetSize.Unit);
        var upperBound = new FileSize(targetSize.Value * 1.05f, targetSize.Unit);

        await Assert.That(actualSize).IsGreaterThanOrEqualTo(lowerBound);
        await Assert.That(actualSize).IsLessThanOrEqualTo(upperBound);
    }

    public static async Task AssertAllLinesMatchFormat(string filePath)
    {
        using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
        using var reader = new StreamReader(fileStream);

        var lineCount = 0;

        while (await reader.ReadLineAsync() is { } line)
        {
            var match = LineFormatRegex.Match(line);

            await Assert.That(match.Success)
                .IsTrue()
                .Because($"Line {lineCount} does not match expected format '<number>. <string>': {line}");

            lineCount++;
        }
    }

    public static async Task AssertFileLineCountMatches(string filePath, int expectedCount)
    {
        var actualCount = await CountFileLinesAsync(filePath);

        await Assert.That(actualCount)
            .IsEqualTo(expectedCount)
            .Because($"Output file should contain {expectedCount} lines");
    }

    public static async Task AssertFileLineCountMatches(string inputFilePath, string outputFilePath)
    {
        var expectedCount = await CountFileLinesAsync(inputFilePath);
        var actualCount = await CountFileLinesAsync(outputFilePath);

        await Assert.That(actualCount)
            .IsEqualTo(expectedCount)
            .Because($"Output file should contain {expectedCount} lines");
    }

    private static async Task<int> CountFileLinesAsync(string filePath)
    {
        var count = 0;

        using var reader = new StreamReader(filePath);

        while (await reader.ReadLineAsync() != null)
            count++;

        return count;
    }

    public static async Task AssertFileSizeConsistent(string inputFilePath, string outputFilePath)
    {
        var inputInfo = new FileInfo(inputFilePath);
        var outputInfo = new FileInfo(outputFilePath);

        var inputSize = inputInfo.Length;
        var outputSize = outputInfo.Length;

        const long MinDiscrepancyThreshold = 64 * 1024;
        var percentageThreshold = inputSize * 0.01;
        var discrepancyThreshold = Math.Max(MinDiscrepancyThreshold, (long)percentageThreshold);

        var sizeDifference = Math.Abs(inputSize - outputSize);

        if (sizeDifference <= discrepancyThreshold)
            return;

        await Assert.That(sizeDifference)
            .IsLessThanOrEqualTo(discrepancyThreshold)
            .Because($"Input file ({inputSize} bytes) and output file ({outputSize} bytes) sizes differ by more than threshold ({discrepancyThreshold} bytes)");
    }

    public static async Task AssertFileLinesAreSorted(string filePath)
    {
        using var reader = new StreamReader(filePath);

        var previousLine = await reader.ReadLineAsync();

        if (previousLine == null)
            return;

        var previousRecord = ParseLine(previousLine);
        var lineNumber = 1;

        string? currentLineText;

        while ((currentLineText = await reader.ReadLineAsync()) != null)
        {
            lineNumber++;

            var currentRecord = ParseLine(currentLineText);
            var comparison = CompareSortableLines(previousRecord, currentRecord);

            await Assert.That(comparison)
                .IsLessThanOrEqualTo(0)
                .Because($"Line {lineNumber - 1} ({previousLine}) should be ordered before or equal to line {lineNumber} ({currentLineText})");

            previousRecord = currentRecord;
            previousLine = currentLineText;
        }
    }

    private static SortableLineRecord ParseLine(string line)
    {
        var dotIndex = line.IndexOf('.');

        if (dotIndex == -1)
            throw new FormatException($"Invalid line format: '{line}'");

        var numberPart = line.Substring(0, dotIndex);

        if (!long.TryParse(numberPart, out var number))
            throw new FormatException($"Invalid number in line: '{line}'");

        var stringPart = line.Substring(dotIndex + 2);

        return new SortableLineRecord(number, stringPart, line);
    }

    private static int CompareSortableLines(SortableLineRecord previousLine, SortableLineRecord currentLine)
    {
        var stringComparison = StringComparer.Ordinal.Compare(previousLine.StringPart, currentLine.StringPart);

        if (stringComparison != 0)
            return stringComparison;

        return previousLine.Number.CompareTo(currentLine.Number);
    }
}
