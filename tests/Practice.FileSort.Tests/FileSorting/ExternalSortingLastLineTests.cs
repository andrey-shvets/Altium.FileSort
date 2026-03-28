using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies;

namespace Practice.FileSort.Tests.FileSorting;

[NotInParallel]
public class ExternalSortingLastLineTests : FileSorterBase
{
    [Test]
    [MethodDataSource(nameof(ExternalStrategies))]
    public async Task Sort_LastLineWithoutNewline_WritesAllLinesSorted(ISorting sorting)
    {
        var output = await SortText(sorting, "3. c\n1. a\n2. b");

        await Assert.That(output).IsEqualTo("1. a\n2. b\n3. c\n");
    }

    [Test]
    [MethodDataSource(nameof(ExternalStrategies))]
    public async Task Sort_SingleLineWithoutNewline_WritesLine(ISorting sorting)
    {
        var output = await SortText(sorting, "1. a");

        await Assert.That(output).IsEqualTo("1. a\n");
    }

    [Test]
    [MethodDataSource(nameof(ExternalStrategies))]
    public async Task Sort_LastLineSplitOverReadBuffers_WritesCompleteLine(ISorting sorting)
    {
        // The pipe reads blocks of 4096 bytes. The last line covers bytes 4000 to 4399.
        var firstLines = string.Concat(Enumerable.Range(10, 40).Select(number => $"{number}. {new string('b', 95)}\n"));
        var lastLine = $"1. {new string('a', 397)}";

        await Assert.That(firstLines.Length).IsEqualTo(4000);
        await Assert.That(lastLine.Length).IsEqualTo(400);

        var output = await SortText(sorting, firstLines + lastLine);

        await Assert.That(output).IsEqualTo($"{lastLine}\n{firstLines}");
    }

    [Test]
    [MethodDataSource(nameof(ExternalStrategiesWithOneLinePerChunk))]
    public async Task Sort_LastLineWithoutNewlineInOwnChunk_WritesAllLinesSorted(ISorting sorting)
    {
        var output = await SortText(sorting, "3. c\n1. a\n2. b");

        await Assert.That(output).IsEqualTo("1. a\n2. b\n3. c\n");
    }

    [Test]
    [MethodDataSource(nameof(ExternalStrategies))]
    public async Task Sort_LastLineEndsWithCarriageReturnOnly_WritesLineWithoutCarriageReturn(ISorting sorting)
    {
        var output = await SortText(sorting, "3. c\r\n1. a\r\n2. b\r");

        await Assert.That(output).IsEqualTo("1. a\n2. b\n3. c\n");
    }

    [Test]
    [MethodDataSource(nameof(ExternalStrategies))]
    public async Task Sort_LastLineIsCarriageReturnOnly_WritesNoAdditionalLine(ISorting sorting)
    {
        var output = await SortText(sorting, "2. b\n1. a\n\r");

        await Assert.That(output).IsEqualTo("1. a\n2. b\n");
    }

    [Test]
    [MethodDataSource(nameof(ExternalStrategies))]
    public async Task Sort_LastLineEndsWithNewline_WritesNoAdditionalLine(ISorting sorting)
    {
        var outputOfUnixFile = await SortText(sorting, "2. b\n1. a\n");
        var outputOfWindowsFile = await SortText(sorting, "2. b\r\n1. a\r\n");

        await Assert.That(outputOfUnixFile).IsEqualTo("1. a\n2. b\n");
        await Assert.That(outputOfWindowsFile).IsEqualTo("1. a\n2. b\n");
    }

    [Test]
    [MethodDataSource(nameof(ExternalStrategies))]
    public async Task Sort_EmptyFile_WritesEmptyFile(ISorting sorting)
    {
        var output = await SortText(sorting, string.Empty);

        await Assert.That(output).IsEqualTo(string.Empty);
    }

    public static IEnumerable<Func<ISorting>> ExternalStrategies()
    {
        yield return () => new ExternalMergeSorting();
        yield return () => new ConcurrentExternalMergeSorting();
    }

    public static IEnumerable<Func<ISorting>> ExternalStrategiesWithOneLinePerChunk()
    {
        var chunkSize = new FileSize(1, FileSizeUnit.Bytes);

        yield return () => new ExternalMergeSorting(chunkSize);
        yield return () => new ConcurrentExternalMergeSorting(chunkSize);
    }

    private async Task<string> SortText(ISorting sorting, string input)
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await File.WriteAllTextAsync(inputPath, input);
        await sorting.Sort(inputPath, outputPath);

        return await File.ReadAllTextAsync(outputPath);
    }
}
