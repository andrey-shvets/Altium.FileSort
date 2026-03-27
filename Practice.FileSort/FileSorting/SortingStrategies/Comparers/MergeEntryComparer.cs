namespace Practice.FileSort.FileSorting.SortingStrategies.Comparers
{
    public sealed class MergeEntryComparer : IComparer<(long Number, string StringPart)>
    {
        public static readonly MergeEntryComparer Instance = new();

        private MergeEntryComparer()
        { }

        public int Compare((long Number, string StringPart) x, (long Number, string StringPart) y)
        {
            var cmp = string.CompareOrdinal(x.StringPart, y.StringPart);

            if (cmp != 0)
                return cmp;

            return x.Number.CompareTo(y.Number);
        }
    }
}
