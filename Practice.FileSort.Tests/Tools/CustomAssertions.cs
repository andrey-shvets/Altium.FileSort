using static Practice.FileSort.Tests.SharedTestData;

namespace Practice.FileSort.Tests.Tools;

public static class CustomAssertions
{
    public static async Task AssertFileSizeIsCorrect(string filePath, double targetSizeMb)
    {
        var fileInfo = new FileInfo(filePath);
        var actualSizeMb = fileInfo.Length / (1024.0 * 1024.0);
        var tolerance = targetSizeMb * 0.05;

        await Assert.That(actualSizeMb).IsGreaterThanOrEqualTo(targetSizeMb - tolerance);
        await Assert.That(actualSizeMb).IsLessThanOrEqualTo(targetSizeMb + tolerance);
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
