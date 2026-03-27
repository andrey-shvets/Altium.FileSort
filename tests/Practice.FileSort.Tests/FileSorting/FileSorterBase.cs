using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using static Practice.FileSort.Tests.Tools.TestTools;
using static Practice.FileSort.Tools.FileSortUtilities;

namespace Practice.FileSort.Tests.FileSorting;

public abstract class FileSorterBase
{
    protected static string TestBaseFolder { get; } = Path.Combine(SharedTestData.BaseTestFolder, "FileSorterTests");
    protected static LargeSortConfiguration Configuration { get; private set; } = new() { MaxAllowedFileSize = 1.Mb() };
    protected static TestFileGenerator FileGenerator { get; private set; } = new TestFileGenerator(Configuration);

    [Before(TestSession)]
    public static async Task TestSessionSetUp()
    {
        TryDeleteDirectory(TestBaseFolder);

        if (!Directory.Exists(TestBaseFolder))
            Directory.CreateDirectory(TestBaseFolder);

        await Task.CompletedTask;
    }

    /// <summary>
    /// Generates a unique file path for a test file based on the current test context.
    /// </summary>
    /// <remarks>The generated file name includes the current test name if <paramref name="prefix"/> is not provided.</remarks>
    public string GenerateTestFilePath(string? prefix = null, string? suffix = null)
    {
        prefix ??= TestContext.Current!.Metadata.TestName;

        if (!string.IsNullOrEmpty(suffix))
            suffix = $"_{suffix}";

        var fileName = $"{prefix}{suffix}_{GenerateUniqueString()}.txt";

        return Path.Combine(TestBaseFolder, fileName);
    }

    protected string GenerateTestInputPath(string? prefix = null) => GenerateTestFilePath(prefix, "input");

    protected string GenerateTestOutputPath(string? prefix = null) => GenerateTestFilePath(prefix, "output");
}
