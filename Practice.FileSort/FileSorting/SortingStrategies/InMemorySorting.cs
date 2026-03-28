using Practice.FileSort.FileSorting.SortingStrategies.Comparers;
using static Practice.FileSort.Tools.BinaryUtilities;

namespace Practice.FileSort.FileSorting.SortingStrategies;

/// <summary>
/// Single-threaded in-memory sort.
/// </summary>
/// <remarks>
/// Loads the entire file into memory and sorts it in a single pass.
/// </remarks>
public class InMemorySorting : ISorting
{
    public async Task Sort(string inputFilePath, string outputFilePath)
    {
        var lines = await ReadAllLines(inputFilePath);
        Array.Sort(lines, ParsedLineComparer.Instance);
        await WriteAllLines(outputFilePath, lines);
    }
}
