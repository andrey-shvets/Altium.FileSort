namespace Practice.FileSort.Abstractions;

public static class FileSizeExtensions
{
    public static FileSize Mb<T>(this T value)
        where T : System.Numerics.INumber<T>
        => FileSize.FromMegabytes(double.CreateChecked(value));

    public static FileSize Kb<T>(this T value)
        where T : System.Numerics.INumber<T>
        => FileSize.FromKilobytes(double.CreateChecked(value));

    public static FileSize Gb<T>(this T value)
        where T : System.Numerics.INumber<T>
        => FileSize.FromGigabytes(double.CreateChecked(value));

    public static FileSize Bytes<T>(this T value)
        where T : System.Numerics.INumber<T>
        => FileSize.FromBytes(double.CreateChecked(value));
}
