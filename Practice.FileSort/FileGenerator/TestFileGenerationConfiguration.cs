using Practice.FileSort.Abstractions;

namespace Practice.FileSort.FileGenerator;

public record TestFileGenerationConfiguration
{
    private const double MaxAllowedDiskConsumptionPercentHardLimit = 75;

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

    public FileSize MaxAllowedFileSize { get; init; } = 500.Mb();
}
