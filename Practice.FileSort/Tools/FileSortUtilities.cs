namespace Practice.FileSort.Tools;

public static class FileSortUtilities
{
    public static string FormatElapsedTime(TimeSpan elapsed)
    {
        if (elapsed.TotalHours >= 1)
            return elapsed.ToString(@"hh\:mm\:ss");

        if (elapsed.TotalMinutes >= 1)
            return elapsed.ToString(@"mm\:ss");

        return elapsed.ToString(@"ss\.fff") + " s";
    }

    public static void EnsureDirectoryExists(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
    }

    public static string GenerateTempFolderPath()
        => Path.Combine(Path.GetTempPath(), $"FileSort_{DateTime.UtcNow:yyyyMMdd_HHmmss}");

    public static bool TryDeleteDirectory(string directoryPath)
    {
        try
        {
            if (Directory.Exists(directoryPath))
                Directory.Delete(directoryPath, true);

            return true;
        }
        catch
        {
        }

        return false;
    }
}
