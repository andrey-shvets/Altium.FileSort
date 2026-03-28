using System.Buffers;
using System.Text;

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

    public static ParsedLine Parse(ReadOnlySequence<byte> lineSequence)
    {
        var length = (int)lineSequence.Length;
        var rentedBytes = ArrayPool<byte>.Shared.Rent(length);

        try
        {
            lineSequence.CopyTo(rentedBytes);
            return Parse(Encoding.UTF8.GetString(rentedBytes, 0, length));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rentedBytes);
        }
    }

    public static ParsedLine Parse(string raw)
    {
        var dotIndex = raw.IndexOf('.');
        var number = long.Parse(raw.AsSpan(0, dotIndex));
        return new ParsedLine(number, raw, dotIndex + 2);
    }
}
