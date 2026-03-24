using Practice.FileSort.Abstractions;
using static Practice.FileSort.Tests.Tools.CustomAssertions;

namespace Practice.FileSort.Tests.FileGenerator;

public class TestFileGeneratorTests : TestFileGeneratorBase
{
    [Test]
    public async Task Generate_CreatesFileWithCorrectSizeAndDataFormat()
    {
        var outputPath = GenerateTestFilePath();
        var targetSize = FileSize.FromMegabytes(0.5);

        Generator.Generate(outputPath, targetSize);

        await Assert.That(File.Exists(outputPath)).IsTrue();

        await AssertFileSizeIsCorrect(outputPath, targetSize);
        await AssertAllLinesMatchFormat(outputPath);
    }
}
