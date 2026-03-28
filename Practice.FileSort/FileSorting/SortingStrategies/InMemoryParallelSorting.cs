using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.Tools.BinaryUtilities;

namespace Practice.FileSort.FileSorting.SortingStrategies;

/// <summary>
/// Multi-threaded in-memory sort that exploits all available CPU cores.
/// </summary>
/// <remarks>
/// Loads the entire file into memory, divides it into partitions sorted in parallel,
/// then merges the partitions into a single sorted output.
/// </remarks>
public class InMemoryParallelSorting : ISorting
{
    private const int SequentialSortThreshold = 10000;

    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        var lines = await ReadAllLines(inputFilePath);
        ParallelSortLinesInPlace(lines);
        await WriteAllLines(outputFilePath, lines);
    }

    private static void ParallelSortLinesInPlace(ParsedLine[] lines)
    {
        if (lines.Length == 0)
            return;

        if (lines.Length < SequentialSortThreshold)
        {
            Array.Sort(lines, ParsedLineComparer.Instance);
            return;
        }

        var partitionSize = (lines.Length + Environment.ProcessorCount - 1) / Environment.ProcessorCount;

        SortPartitionsInParallel(lines, partitionSize);
        MergeSortedPartitions(lines, partitionSize);
    }

    private static void SortPartitionsInParallel(ParsedLine[] lines, int partitionSize)
    {
        Parallel.For(0, Environment.ProcessorCount, partitionIndex =>
        {
            var partitionStart = partitionIndex * partitionSize;
            var partitionEnd = Math.Min(partitionStart + partitionSize, lines.Length);

            if (partitionStart < partitionEnd)
                Array.Sort(lines, partitionStart, partitionEnd - partitionStart, ParsedLineComparer.Instance);
        });
    }

    private static void MergeSortedPartitions(ParsedLine[] lines, int partitionSize)
    {
        var buffer = new ParsedLine[lines.Length];

        for (var windowSize = partitionSize; windowSize < lines.Length; windowSize *= 2)
        {
            MergeAdjacentWindows(lines, buffer, windowSize);
            Array.Copy(buffer, lines, lines.Length);
        }
    }

    private static void MergeAdjacentWindows(ParsedLine[] source, ParsedLine[] destination, int windowSize)
    {
        for (var windowStart = 0; windowStart < source.Length; windowStart += windowSize * 2)
        {
            var leftEnd = Math.Min(windowStart + windowSize, source.Length);
            var rightEnd = Math.Min(windowStart + windowSize * 2, source.Length);

            var hasTwoWindows = leftEnd < rightEnd;

            if (hasTwoWindows)
                MergeTwoSortedWindows(source, destination, windowStart, leftEnd, rightEnd);
            else
                Array.Copy(source, windowStart, destination, windowStart, rightEnd - windowStart);
        }
    }

    private static void MergeTwoSortedWindows(
        ParsedLine[] source,
        ParsedLine[] destination,
        int leftStart,
        int rightStart,
        int rightEnd)
    {
        var leftCursor = leftStart;
        var rightCursor = rightStart;
        var destinationCursor = leftStart;

        while (leftCursor < rightStart && rightCursor < rightEnd)
        {
            var takeFromLeft = ParsedLineComparer.Instance.Compare(source[leftCursor], source[rightCursor]) <= 0;

            destination[destinationCursor++] = takeFromLeft
                ? source[leftCursor++]
                : source[rightCursor++];
        }

        while (leftCursor < rightStart)
            destination[destinationCursor++] = source[leftCursor++];

        while (rightCursor < rightEnd)
            destination[destinationCursor++] = source[rightCursor++];
    }
}
