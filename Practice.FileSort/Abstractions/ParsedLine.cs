namespace Practice.FileSort.Abstractions;

public readonly struct ParsedLine
{
    public readonly long Number;
    public readonly string Raw;
    public readonly int StringPartOffset;

    public ParsedLine(long number, string raw, int stringPartOffset)
    {
        Number = number;
        Raw = raw;
        StringPartOffset = stringPartOffset;
    }

    public ReadOnlySpan<char> StringPart => Raw.AsSpan(StringPartOffset);
}
