using BenchmarkDotNet.Attributes;

namespace Practice.FileSort.Benchmarks;

public abstract class BenchmarkBase
{
    protected string RootFolder { get; private set; } = null!;

    private const string FolderPrefix = "Benchmarks_";

    [GlobalSetup]
    public void GlobalSetup()
    {
        var tempDirectory = Path.GetTempPath();

        CleanUpOldFolders(tempDirectory);

        RootFolder = Path.Combine(tempDirectory, $"{FolderPrefix}{Guid.NewGuid()}");
        Directory.CreateDirectory(RootFolder);
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        if (Directory.Exists(RootFolder))
            Directory.Delete(RootFolder, true);
    }

    protected string CreateOutputPath()
    {
        return Path.Combine(RootFolder, $"benchmarkFile_{Guid.NewGuid()}.txt");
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
