namespace Practice.FileSort.FileGenerator;

using System.Diagnostics;
using System.Text;
using Practice.FileSort.Logging;
using Microsoft.Extensions.Logging;

public class TestFileGenerator
{
    private Random Random { get; } = new();
    private TestFileGenerationConfiguration Configuration { get; }
    private ILogger<TestFileGenerator> Logger { get; }

    public TestFileGenerator() : this(new TestFileGenerationConfiguration())
    {
    }

    public TestFileGenerator(TestFileGenerationConfiguration configuration, ILogger<TestFileGenerator>? logger = null)
    {
        Configuration = configuration;
        Logger = logger ?? LoggerCreator.CreateNone<TestFileGenerator>();
    }

    public void Generate(string outputPath, float targetFileSizeMb)
    {
        Generate(outputPath, FileSize.FromMegabytes(targetFileSizeMb));
    }

    public void Generate(string outputPath, FileSize targetFileSize)
    {
        ValidateInput(outputPath, targetFileSize);
        EnsureDirectoryExists(outputPath);

        var targetSizeBytes = (long)targetFileSize.Bytes;
        var currentSizeBytes = 0L;

        var startTimestamp = Stopwatch.GetTimestamp();

        using var fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536);
        using var writer = new StreamWriter(fileStream, Encoding.UTF8, 65536);

        while (currentSizeBytes < targetSizeBytes)
        {
            var line = GenerateRandomLine();
            writer.WriteLine(line);
            currentSizeBytes += Encoding.UTF8.GetByteCount(line) + Environment.NewLine.Length;
        }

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

        return elapsed.ToString(@"ss\.fff");
    }

    private void ValidateInput(string outputPath, FileSize targetFileSize)
    {
        ValidateOutputPath(outputPath);

        if (targetFileSize.Bytes <= 0)
            throw new ArgumentException("Target size must be positive", nameof(targetFileSize));

        if (targetFileSize > Configuration.MaxAllowedFileSize)
            throw new ArgumentOutOfRangeException(nameof(targetFileSize), $"Target size {targetFileSize} exceeds maximum allowed size {Configuration.MaxAllowedFileSize}");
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

    private string GenerateRandomLine()
    {
        var number = Random.Next(1, int.MaxValue);
        var text = GenerateRandomString();
        return $"{number}. {text}";
    }

    private string GenerateRandomString()
    {
        var length = Random.Next(1, 129);
        var stringBuilder = new StringBuilder(length);

        for (var i = 0; i < length; i++)
        {
            var character = (char)Random.Next(0, 2) == 0
                ? (char)Random.Next('A', 'Z' + 1)
                : (char)Random.Next('a', 'z' + 1);

            stringBuilder.Append(character);
        }

        return stringBuilder.ToString();
    }
}
