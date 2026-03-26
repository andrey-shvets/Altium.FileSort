using BenchmarkDotNet.Attributes;

namespace Practice.FileSort.Benchmarks;

public abstract class BenchmarkBase
{
    protected string BaseFolder { get; private set; } = null!;

    private const string FolderPrefix = "Benchmarks_";

    [GlobalSetup]
    public void GlobalSetup()
    {
        var tempDirectory = Path.GetTempPath();

        CleanUpOldFolders(tempDirectory);

        BaseFolder = Path.Combine(tempDirectory, $"{FolderPrefix}{DateTime.UtcNow:yyyyMMdd_HHmmss}");
        Directory.CreateDirectory(BaseFolder);
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        if (Directory.Exists(BaseFolder))
            Directory.Delete(BaseFolder, true);
    }

    public string GenerateTestFilePath(string? suffix = null)
    {
        if (!string.IsNullOrEmpty(suffix))
            suffix = $"_{suffix}";

        var prefix = "benchmarkFile_";

        var fileName = $"{prefix}{suffix}_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Random.Shared.Next(1000, 9999)}.txt";

        return Path.Combine(BaseFolder, fileName);
    }

    protected string GenerateInputPath() => GenerateTestFilePath("input");

    protected string GenerateOutputPath() => GenerateTestFilePath("output");

    private static void CleanUpOldFolders(string baseFolder)
    {
        var oldFolders = Directory.GetDirectories(baseFolder, $"{FolderPrefix}*");

        foreach (var folder in oldFolders)
        {
            try
            {
                Directory.Delete(folder, true);
            }
            catch
            {
            }
        }
    }
}
