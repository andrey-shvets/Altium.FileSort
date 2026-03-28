namespace Practice.FileSort.Abstractions;

public record LargeSortConfiguration
{
    private const double MaxAllowedDiskConsumptionPercentHardLimit = 75;

    public static FileSize DefaultChunkSize { get; } = 100.Mb();

    public double MaxAllowedDiskConsumptionPercent
    {
        get;
        init
        {
            field = value is > 0 and <= MaxAllowedDiskConsumptionPercentHardLimit
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), value, $"Value must be between 0 and {MaxAllowedDiskConsumptionPercentHardLimit}.");
        }
    } = 25;

    public FileSize MaxAllowedFileSize { get; init; } = 1024.Mb();

    public FileSize ChunkSize { get; init; } = DefaultChunkSize;
}
