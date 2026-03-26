using BenchmarkDotNet.Attributes;

namespace Practice.FileGenerator.Benchmarks;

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

    protected string GenerateOutputPath()
    {
        return Path.Combine(BaseFolder, $"benchmarkFile_{DateTime.UtcNow:yyyyMMdd_HHmmss}.txt");
    }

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
