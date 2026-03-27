namespace Practice.FileSort.FileSorting.SortingStrategies.Comparers;

public class SortableLineComparer : IComparer<(long Number, string StringPart)>
{
    public int Compare((long Number, string StringPart) previous, (long Number, string StringPart) current)
    {
        var stringComparison = StringComparer.Ordinal.Compare(previous.StringPart, current.StringPart);

        if (stringComparison != 0)
            return stringComparison;

        return previous.Number.CompareTo(current.Number);
    }
}
