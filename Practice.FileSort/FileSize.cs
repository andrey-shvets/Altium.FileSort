namespace Practice.FileSort;

public record FileSize : IComparable<FileSize>
{
    private const float Tolerance = 0.001f;

    public float Value { get; }
    public FileSizeUnit Unit { get; }

    public FileSize(float value, FileSizeUnit unit)
    {
        if (value <= 0)
            throw new ArgumentOutOfRangeException(nameof(value), "Value must be positive");

        var bytes = Convert(value, unit, FileSizeUnit.Bytes);

        if (bytes < 1f)
            throw new ArgumentOutOfRangeException(nameof(value), "Size must be at least 1 byte");

        Value = value;
        Unit = unit;
    }

    public override string ToString() => $"{Value} {Unit}";

    public static FileSize FromBytes(float bytes) => new(bytes, FileSizeUnit.Bytes);

    public static FileSize FromKilobytes(float kilobytes) => new(kilobytes, FileSizeUnit.KB);

    public static FileSize FromMegabytes(float megabytes) => new(megabytes, FileSizeUnit.MB);

    public static FileSize FromGigabytes(float gigabytes) => new(gigabytes, FileSizeUnit.GB);

    public float Bytes => Convert(Value, Unit, FileSizeUnit.Bytes);

    public float Kilobytes => Convert(Value, Unit, FileSizeUnit.KB);

    public float Megabytes => Convert(Value, Unit, FileSizeUnit.MB);

    public float Gigabytes => Convert(Value, Unit, FileSizeUnit.GB);

    public int CompareTo(FileSize? other)
    {
        if (other is null)
            return 1;

        var difference = Bytes - other.Bytes;

        if (Math.Abs(difference) < Tolerance)
            return 0;

        return difference < 0 ? -1 : 1;
    }

    public virtual bool Equals(FileSize? other)
    {
        if (ReferenceEquals(this, other))
            return true;

        if (other is null)
            return false;

        return CompareTo(other) == 0;
    }

    public override int GetHashCode() => HashCode.Combine(Value, Unit);

    public static bool operator <(FileSize left, FileSize right) => left.Bytes < right.Bytes;

    public static bool operator >(FileSize left, FileSize right) => left.Bytes > right.Bytes;

    public static bool operator <=(FileSize left, FileSize right) => left.Bytes <= right.Bytes;

    public static bool operator >=(FileSize left, FileSize right) => left.Bytes >= right.Bytes;

    private static float Convert(float value, FileSizeUnit from, FileSizeUnit to)
    {
        if (from == to)
            return value;

        var bytes = from switch
        {
            FileSizeUnit.Bytes => value,
            FileSizeUnit.KB => value * 1024,
            FileSizeUnit.MB => value * 1024 * 1024,
            FileSizeUnit.GB => value * 1024 * 1024 * 1024,
            _ => throw new InvalidOperationException($"Unknown unit: {from}")
        };

        return to switch
        {
            FileSizeUnit.Bytes => bytes,
            FileSizeUnit.KB => bytes / 1024,
            FileSizeUnit.MB => bytes / (1024 * 1024),
            FileSizeUnit.GB => bytes / (1024 * 1024 * 1024),
            _ => throw new InvalidOperationException($"Unknown unit: {to}")
        };
    }
}
