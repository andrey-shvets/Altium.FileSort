using Practice.FileSort.Abstractions;

namespace Practice.FileSort.FileSorting.SortingStrategies.Comparers;

public sealed class ParsedLineComparer : IComparer<ParsedLine>
{
    public static readonly ParsedLineComparer Instance = new();

    private ParsedLineComparer()
    { }

    public int Compare(ParsedLine x, ParsedLine y)
    {
        var cmp = x.StringPart.CompareTo(y.StringPart, StringComparison.Ordinal);

        if (cmp != 0)
            return cmp;

        return x.Number.CompareTo(y.Number);
    }
}
