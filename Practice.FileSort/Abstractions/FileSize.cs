namespace Practice.FileSort.Abstractions;

public record FileSize : IComparable<FileSize>
{
    private decimal ValueInBytes { get; }
    public double Value { get; }
    public FileSizeUnit Unit { get; }

    public FileSize(double value, FileSizeUnit unit)
    {
        Value = value;
        Unit = unit;
        ValueInBytes = CalculateBytes(value, unit);
    }

    public override string ToString() => $"{Value} {Unit}";

    public static FileSize FromBytes(double bytes) => new(bytes, FileSizeUnit.Bytes);
    public static FileSize FromKilobytes(double kilobytes) => new(kilobytes, FileSizeUnit.KB);
    public static FileSize FromMegabytes(double megabytes) => new(megabytes, FileSizeUnit.MB);
    public static FileSize FromGigabytes(double gigabytes) => new(gigabytes, FileSizeUnit.GB);

    public double Bytes => (double)ConvertFromBytes(ValueInBytes, FileSizeUnit.Bytes);
    public double Kilobytes => (double)ConvertFromBytes(ValueInBytes, FileSizeUnit.KB);
    public double Megabytes => (double)ConvertFromBytes(ValueInBytes, FileSizeUnit.MB);
    public double Gigabytes => (double)ConvertFromBytes(ValueInBytes, FileSizeUnit.GB);

    public int CompareTo(FileSize? other)
    {
        if (other is null)
            return 1;

        return ValueInBytes.CompareTo(other.ValueInBytes);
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

    public static bool operator <(FileSize left, FileSize right) => left.ValueInBytes < right.ValueInBytes;
    public static bool operator >(FileSize left, FileSize right) => left.ValueInBytes > right.ValueInBytes;
    public static bool operator <=(FileSize left, FileSize right) => left.ValueInBytes <= right.ValueInBytes;
    public static bool operator >=(FileSize left, FileSize right) => left.ValueInBytes >= right.ValueInBytes;

    public static decimal CalculateBytes(double value, FileSizeUnit unit)
    {
        var valueInBytes = (decimal)value;

        return unit switch
        {
            FileSizeUnit.Bytes => valueInBytes,
            FileSizeUnit.KB => valueInBytes * 1024m,
            FileSizeUnit.MB => valueInBytes * 1024m * 1024m,
            FileSizeUnit.GB => valueInBytes * 1024m * 1024m * 1024m,
            _ => throw new InvalidOperationException($"Unknown unit: {unit}")
        };
    }

    public static decimal ConvertFromBytes(decimal bytes, FileSizeUnit to)
    {
        return to switch
        {
            FileSizeUnit.Bytes => bytes,
            FileSizeUnit.KB => bytes / 1024m,
            FileSizeUnit.MB => bytes / (1024m * 1024m),
            FileSizeUnit.GB => bytes / (1024m * 1024m * 1024m),
            _ => throw new InvalidOperationException($"Unknown unit: {to}")
        };
    }
}
