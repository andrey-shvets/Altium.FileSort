using Practice.FileSort.Abstractions;
using static Practice.FileSort.Tests.Abstractions.SharedTestData;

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
}
