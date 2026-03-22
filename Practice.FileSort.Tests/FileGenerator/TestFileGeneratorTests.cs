using Practice.FileSort.FileGenerator;
using static Practice.FileSort.Tests.Tools.CustomAssertions;

namespace Practice.FileSort.Tests.FileGenerator;

public class TestFileGeneratorTests
{
    private TestFileGenerator Generator { get; } = new();

    [Test]
    public async Task Generate_CreatesFileWithCorrectSizeAndFormat()
    {
        var outputPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.txt");
        var targetSizeMb = 0.5;

        Generator.Generate(outputPath, targetSizeMb);

        await Assert.That(File.Exists(outputPath)).IsTrue();
        await AssertFileSizeIsCorrect(outputPath, targetSizeMb);

        await AssertAllLinesMatchFormat(outputPath);
    }
}
