using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies;

namespace Practice.FileSort.Tests.FileSorting;

/// <remarks>
/// Every line is a separate chunk. Retries are off, because they would hide race conditions.
/// </remarks>
[NotInParallel]
[Retry(0)]
public class ConcurrentExternalMergeSortingTests : FileSorterBase
{
    private const int LineCount = 50;
    private const int ParallelChunks = 3;

    private static FileSize OneLinePerChunk { get; } = new(1, FileSizeUnit.Bytes);
    private static TimeSpan TimeLimit { get; } = TimeSpan.FromSeconds(5);
    private static string SortedLines { get; } = string.Concat(Enumerable.Range(1, LineCount).Select(number => $"{number}. text\n"));

    [Test]
    [Arguments(1)]
    [Arguments(3)]
    public async Task Sort_ManyChunks_WritesAllLinesSorted(int parallelChunks)
    {
        var (inputPath, outputPath) = await WriteInput(CreateLines());

        await RunSort(new ConcurrentExternalMergeSorting(OneLinePerChunk, parallelChunks), inputPath, outputPath);

        await Assert.That(await File.ReadAllTextAsync(outputPath)).IsEqualTo(SortedLines);
    }

    [Test]
    public async Task Sort_SortingIsSlow_SortsAtMostParallelChunksAtOnce()
    {
        var (inputPath, outputPath) = await WriteInput(CreateLines());
        var activeCalls = 0;
        var highestActiveCalls = 0;
        var countLock = new Lock();

        var sorting = new ObservedSorting
        {
            BeforeSort = _ =>
            {
                lock (countLock)
                    highestActiveCalls = Math.Max(highestActiveCalls, ++activeCalls);

                SpinWait.SpinUntil(() => Volatile.Read(ref highestActiveCalls) >= ParallelChunks, TimeSpan.FromSeconds(1));
                Thread.Sleep(20);

                lock (countLock)
                    activeCalls--;
            }
        };

        await RunSort(sorting, inputPath, outputPath);

        await Assert.That(highestActiveCalls).IsEqualTo(ParallelChunks);
        await Assert.That(await File.ReadAllTextAsync(outputPath)).IsEqualTo(SortedLines);
    }

    [Test]
    public async Task Sort_WritingIsBlocked_StopsReadingAndSorting()
    {
        // One chunk in the writer, then a full channel, then one chunk held by each worker.
        const int expectedSortedChunks = 1 + ParallelChunks + ParallelChunks;

        var (inputPath, outputPath) = await WriteInput(CreateLines());
        using var writingAllowed = new ManualResetEventSlim();
        var sortedChunks = 0;

        var sorting = new ObservedSorting
        {
            BeforeSort = _ => Interlocked.Increment(ref sortedChunks),
            BeforeWrite = _ => writingAllowed.Wait()
        };

        var sortTask = Task.Run(() => sorting.Sort(inputPath, outputPath));

        try
        {
            SpinWait.SpinUntil(() => Volatile.Read(ref sortedChunks) >= expectedSortedChunks, TimeLimit);
            await Task.Delay(300);

            await Assert.That(Volatile.Read(ref sortedChunks)).IsEqualTo(expectedSortedChunks);

            // The reader keeps the input file open until it has handed over all chunks.
            await Assert.That(CanOpenForWriting(inputPath)).IsFalse();
        }
        finally
        {
            writingAllowed.Set();
            await sortTask.WaitAsync(TimeLimit);
        }

        await Assert.That(await File.ReadAllTextAsync(outputPath)).IsEqualTo(SortedLines);
        await Assert.That(CanOpenForWriting(inputPath)).IsTrue();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Sort_SortingFails_ThrowsOriginalError(bool onlyFirstChunk)
    {
        var (inputPath, outputPath) = await WriteInput(CreateLines());
        var originalError = new InvalidOperationException("Sorting failed.");

        // The first line of the input has the highest number.
        var sorting = new ObservedSorting
        {
            BeforeSort = chunk => ThrowIf(!onlyFirstChunk || chunk[0].Number == LineCount, originalError)
        };

        var error = await CatchSortError(sorting, inputPath, outputPath);

        await Assert.That(error).IsSameReferenceAs(originalError);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Sort_WritingFails_ThrowsOriginalError(bool onlyFirstChunk)
    {
        var (inputPath, outputPath) = await WriteInput(CreateLines());
        var originalError = new InvalidOperationException("Writing failed.");

        var sorting = new ObservedSorting
        {
            BeforeWrite = chunkNumber => ThrowIf(!onlyFirstChunk || chunkNumber == 0, originalError)
        };

        var error = await CatchSortError(sorting, inputPath, outputPath);

        await Assert.That(error).IsSameReferenceAs(originalError);
    }

    [Test]
    public async Task Sort_ReadingFails_ThrowsOriginalError()
    {
        var lines = CreateLines();
        lines[39] = "x. text";
        var (inputPath, outputPath) = await WriteInput(lines);

        var error = await CatchSortError(new ConcurrentExternalMergeSorting(OneLinePerChunk, ParallelChunks), inputPath, outputPath);

        await Assert.That(error).IsTypeOf<FormatException>();
    }

    [Test]
    public async Task Sort_LineIsTooLong_ThrowsError()
    {
        var lines = CreateLines();
        lines[0] = $"1. {new string('a', 5000)}";
        var (inputPath, outputPath) = await WriteInput(lines);

        var error = await CatchSortError(new ConcurrentExternalMergeSorting(OneLinePerChunk, ParallelChunks), inputPath, outputPath);

        await Assert.That(error).IsTypeOf<ArgumentException>();
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task Constructor_ParallelChunksBelowOne_ThrowsArgumentOutOfRangeException(int parallelChunks)
    {
        ArgumentOutOfRangeException? error = null;

        try
        {
            _ = new ConcurrentExternalMergeSorting(OneLinePerChunk, parallelChunks);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            error = exception;
        }

        await Assert.That(error?.ParamName).IsEqualTo("parallelChunks");
    }

    private static string[] CreateLines()
        => Enumerable.Range(1, LineCount).Reverse().Select(number => $"{number}. text").ToArray();

    private async Task<(string InputPath, string OutputPath)> WriteInput(string[] lines)
    {
        var inputPath = GenerateTestInputPath();
        await File.WriteAllLinesAsync(inputPath, lines);

        return (inputPath, GenerateTestOutputPath());
    }

    /// <summary>
    /// The time limit also works when <see cref="ISorting.Sort"/> blocks before it returns its task.
    /// </summary>
    private static Task RunSort(ISorting sorting, string inputPath, string outputPath)
        => Task.Run(() => sorting.Sort(inputPath, outputPath)).WaitAsync(TimeLimit);

    private static async Task<Exception?> CatchSortError(ISorting sorting, string inputPath, string outputPath)
    {
        try
        {
            await RunSort(sorting, inputPath, outputPath);
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    private static bool CanOpenForWriting(string filePath)
    {
        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static void ThrowIf(bool condition, Exception exception)
    {
        if (condition)
            throw exception;
    }

    private sealed class ObservedSorting() : ConcurrentExternalMergeSorting(OneLinePerChunk, ConcurrentExternalMergeSortingTests.ParallelChunks)
    {
        public Action<List<ParsedLine>>? BeforeSort { get; init; }
        public Action<int>? BeforeWrite { get; init; }

        internal override void SortChunk(List<ParsedLine> chunk)
        {
            BeforeSort?.Invoke(chunk);
            base.SortChunk(chunk);
        }

        internal override string WriteChunk(int chunkNumber, List<ParsedLine> sortedChunk)
        {
            BeforeWrite?.Invoke(chunkNumber);
            return base.WriteChunk(chunkNumber, sortedChunk);
        }
    }
}
