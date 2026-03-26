using static Practice.FileSort.Tests.SharedTestData;

[assembly: Retry(3)]
[assembly: System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]

namespace Practice.FileSort.Tests;

public class GlobalHooks
{
    private const string FolderPrefix = "FileSortTests_";

    [Before(TestSession)]
    public static void SetUp()
    {
        var baseTempFolder = Path.GetTempPath();

        CleanUpOldTestFolders(baseTempFolder);

        var testSessionFolder = Path.Combine(baseTempFolder, $"{FolderPrefix}{DateTime.UtcNow:yyyyMMdd_HHmmss}");
        Directory.CreateDirectory(testSessionFolder);

        BaseTestFolder = testSessionFolder;
    }

    [After(TestSession)]
    public static void CleanUp()
    {
        if (Directory.Exists(BaseTestFolder))
            Directory.Delete(BaseTestFolder, true);
    }

    private static void CleanUpOldTestFolders(string baseFolder)
    {
        var oldTestFolders = Directory.GetDirectories(baseFolder, $"{FolderPrefix}*");

        foreach (var folder in oldTestFolders)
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
