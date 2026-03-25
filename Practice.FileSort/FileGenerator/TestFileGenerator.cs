using System.Diagnostics;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator.Generators.FileWriters;
using Practice.FileSort.FileGenerator.Generators.LineGenerators;
using Practice.FileSort.Logging;
using Microsoft.Extensions.Logging;

namespace Practice.FileSort.FileGenerator;

public class TestFileGenerator
{
    public TestFileGenerationConfiguration Configuration { private get; init; }
    public IFileWriter FileWriter { private get; init; }
    public ILogger<TestFileGenerator> Logger { private get; init; }

    public TestFileGenerator() : this(new TestFileGenerationConfiguration())
    {
    }

    public TestFileGenerator(TestFileGenerationConfiguration configuration, IFileWriter? fileWriter = null, ILogger<TestFileGenerator>? logger = null)
    {
        Configuration = configuration;
        FileWriter = fileWriter ?? new StreamFileWriter(new CachedWordsLineGenerator());
        Logger = logger ?? LoggerCreator.CreateNone<TestFileGenerator>();
    }

    public void Generate(string outputPath, double targetFileSizeMb)
    {
        Generate(outputPath, FileSize.FromMegabytes(targetFileSizeMb));
    }

    public void Generate(string outputPath, FileSize targetFileSize)
    {
        ValidateInput(outputPath, targetFileSize);
        EnsureDirectoryExists(outputPath);

        var startTimestamp = Stopwatch.GetTimestamp();

        FileWriter.WriteFile(outputPath, targetFileSize);

        var generationTime = Stopwatch.GetElapsedTime(startTimestamp);
        Logger.LogInformation("File generation completed in {ElapsedTime}. File: {FilePath}, Size: {FileSize}",
            FormatElapsedTime(generationTime), outputPath, targetFileSize);
    }

    private string FormatElapsedTime(TimeSpan elapsed)
    {
        if (elapsed.TotalHours >= 1)
            return elapsed.ToString(@"hh\:mm\:ss");

        if (elapsed.TotalMinutes >= 1)
            return elapsed.ToString(@"mm\:ss");

        return elapsed.ToString(@"ss\.fff") + " s";
    }

    private void ValidateInput(string outputPath, FileSize targetFileSize)
    {
        ValidateOutputPath(outputPath);
        ValidateFileSize(targetFileSize);
        ValidateAvailableDiskSpace(outputPath, targetFileSize);
    }

    private void ValidateOutputPath(string outputPath)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
            throw new ArgumentException("Output path cannot be null or empty", nameof(outputPath));

        if (outputPath.Any(c => Path.GetInvalidPathChars().Contains(c)))
            throw new ArgumentException("Output path contains invalid characters", nameof(outputPath));

        var directory = Path.GetDirectoryName(outputPath);

        ValidateFile(outputPath);
        ValidateDirectory(directory);
    }

    private void ValidateFileSize(FileSize targetFileSize)
    {
        if (targetFileSize.Bytes < 1)
            throw new ArgumentOutOfRangeException("Size must be at least 1 byte", nameof(targetFileSize));

        if (targetFileSize > Configuration.MaxAllowedFileSize)
            throw new ArgumentOutOfRangeException(nameof(targetFileSize), $"Target size {targetFileSize} exceeds maximum allowed size {Configuration.MaxAllowedFileSize}");
    }

    private void ValidateAvailableDiskSpace(string outputPath, FileSize targetFileSize)
    {
        var root = Path.GetPathRoot(Path.GetFullPath(outputPath));

        if (string.IsNullOrEmpty(root))
            return;

        var drive = new DriveInfo(root);

        if (!drive.IsReady)
            throw new IOException($"Drive {root} is not ready");

        var availableBytes = drive.AvailableFreeSpace;
        var thresholdBytes = availableBytes * Configuration.MaxAllowedDiskConsumptionPercent / 100;

        if (targetFileSize.Bytes >= thresholdBytes)
        {
            var availableGb = FileSize.ConvertFromBytes(availableBytes, FileSizeUnit.GB);

            throw new IOException(
                $"Target file size ({targetFileSize}) exceeds {Configuration.MaxAllowedDiskConsumptionPercent}% of available disk space " +
                $"({availableGb:F2} GB). Operation aborted to prevent disk exhaustion.");
        }
    }

    private void ValidateFile(string path)
    {
        if (!File.Exists(path))
            return;

        var fileInfo = new FileInfo(path);

        if (fileInfo.IsReadOnly)
            throw new UnauthorizedAccessException($"Cannot overwrite read-only file: {path}");
    }

    private void ValidateDirectory(string? directory)
    {
        // There is an edge case where the folder doesn't exist, but the base folder has no requred permissions. I decided to ignore it.
        if (!Directory.Exists(directory))
            return;

        var dirInfo = new DirectoryInfo(directory);

        if ((dirInfo.Attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
            throw new UnauthorizedAccessException($"No write permission for directory: {directory}");
    }

    private void EnsureDirectoryExists(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
    }
}
