using Practice.FileSort.Abstractions;

namespace Practice.FileSort.Tools;

public static class ValidationTools
{
    public static void ValidateInputFilePath(string inputFilePath)
    {
        ValidateFilePathFormat(inputFilePath);
        ValidateInputFileReadable(inputFilePath);
    }

    private static void ValidateInputFileReadable(string inputFilePath)
    {
        if (!File.Exists(inputFilePath))
            throw new FileNotFoundException($"Input file not found: '{inputFilePath}'", inputFilePath);

        try
        {
            using var stream = File.OpenRead(inputFilePath);
        }
        catch (UnauthorizedAccessException)
        {
            throw new UnauthorizedAccessException($"No read permission for input file: '{inputFilePath}'");
        }
    }

    public static void ValidateOutputPath(string outputPath)
    {
        ValidateFilePathFormat(outputPath);
        ValidateFileIsWritable(outputPath);
        ValidateDirectoryWritable(outputPath);
    }

    private static void ValidateFilePathFormat(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be null, empty, or whitespace.", nameof(filePath));

        if (filePath.Any(c => Path.GetInvalidPathChars().Contains(c)))
            throw new ArgumentException("File path contains invalid characters.", nameof(filePath));
    }

    private static void ValidateFileIsWritable(string path)
    {
        if (!File.Exists(path))
            return;

        var fileInfo = new FileInfo(path);

        if (fileInfo.IsReadOnly)
            throw new UnauthorizedAccessException($"Cannot overwrite read-only file: {path}");
    }

    private static void ValidateDirectoryWritable(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);

        if (string.IsNullOrEmpty(directory))
            return;

        // There is an edge case where the folder doesn't exist, but the base folder has no requred permissions. I decided to ignore it.
        if (!Directory.Exists(directory))
            return;

        var directoryInfo = new DirectoryInfo(directory);

        if ((directoryInfo.Attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
            throw new UnauthorizedAccessException($"No write permission for directory: {directory}");
    }

    public static void ValidateFileSize(string filePath, FileSize maxAllowedFileSize)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"File not found: '{filePath}'", filePath);

        var fileInfo = new FileInfo(filePath);
        var fileSize = FileSize.FromBytes(fileInfo.Length);

        ValidateFileSize(fileSize, maxAllowedFileSize);
    }

    public static void ValidateFileSize(FileSize targetFileSize, FileSize maxAllowedFileSize)
    {
        if (targetFileSize.Bytes < 0)
            throw new ArgumentOutOfRangeException(nameof(targetFileSize), "File size can not be negative.");

        if (targetFileSize.Bytes < 1)
            throw new InvalidOperationException("Size must be at least 1 byte");

        if (targetFileSize > maxAllowedFileSize)
            throw new ArgumentOutOfRangeException(
                $"File size ({targetFileSize}) exceeds the configured maximum ({maxAllowedFileSize}).");
    }

    public static void ValidateAvailableDiskSpace(string inputFilePath, string outputFilePath, double allowedDiskConsumptionPercent)
    {
        var inputFileSize = new FileInfo(inputFilePath).Length;

        ValidateAvailableDiskSpace(outputFilePath, inputFileSize, allowedDiskConsumptionPercent);
    }

    public static void ValidateAvailableDiskSpace(string outputFilePath, FileSize targetFileSize, double allowedDiskConsumptionPercent)
        => ValidateAvailableDiskSpace(outputFilePath, targetFileSize.Bytes, allowedDiskConsumptionPercent);

    public static void ValidateAvailableDiskSpace(string outputFilePath, double targetFileSizeBytes, double allowedDiskConsumptionPercent)
    {
        var root = Path.GetPathRoot(Path.GetFullPath(outputFilePath));

        if (string.IsNullOrEmpty(root))
            return;

        var drive = new DriveInfo(root);

        if (!drive.IsReady)
            throw new IOException($"Drive {root} is not ready");

        var availableBytes = drive.AvailableFreeSpace;
        var thresholdBytes = availableBytes * allowedDiskConsumptionPercent / 100;

        if (targetFileSizeBytes >= thresholdBytes)
        {
            var availableGb = FileSize.ConvertFromBytes(availableBytes, FileSizeUnit.GB);
            var targetFileSize = FileSize.ConvertFromBytes((decimal)targetFileSizeBytes, FileSizeUnit.GB);

            throw new IOException(
                $"Target file size ({targetFileSize}) exceeds {allowedDiskConsumptionPercent}% of available disk space " +
                $"({availableGb:F2} GB). Operation aborted to prevent disk exhaustion.");
        }
    }

    public static (bool IsValid, string? Error) ValidateLineFormat(string line, long lineNumber)
    {
        var dotIndex = line.IndexOf('.');

        if (dotIndex == -1)
            return (false, $"Line {lineNumber}: No dot delimiter found. Expected format 'Number. String'. Got: '{line}'");

        var numberPart = line.AsSpan(0, dotIndex);

        if (!long.TryParse(numberPart, out var number))
            return (false, $"Line {lineNumber}: '{numberPart}' is not a valid non-negative long integer. Got: '{line}'");

        if (number < 0)
            return (false, $"Line {lineNumber}: Number must be non-negative. Got: {number}");

        if (dotIndex + 1 >= line.Length || line[dotIndex + 1] != ' ')
            return (false, $"Line {lineNumber}: Expected space after dot. Got: '{line}'");

        return (true, null);
    }
}
