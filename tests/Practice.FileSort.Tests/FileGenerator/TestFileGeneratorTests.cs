using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.FileGenerator.Generators.FileWriters;
using Practice.FileSort.FileGenerator.Generators.LineGenerators;
using Practice.FileSort.Logging;
using static Practice.FileSort.Tests.Tools.CustomAssertions;

namespace Practice.FileSort.Tests.FileGenerator;

public class TestFileGeneratorTests : TestFileGeneratorBase
{
    [Test]
    [MethodDataSource(nameof(FileWriterDataSource))]
    public async Task Generate_CreatesFileWithCorrectSizeAndDataFormat(IFileWriter fileWriter)
    {
        var logger = LoggerCreator.CreateConsole<TestFileGenerator>();
        var outputPath = GenerateTestFilePath();

        var targetSize = FileSize.FromMegabytes(0.5);
        var generator = new TestFileGenerator(Configuration, fileWriter, logger);

        generator.Generate(outputPath, targetSize);

        await Assert.That(File.Exists(outputPath)).IsTrue();

        await AssertFileSizeIsCorrect(outputPath, targetSize);
        await AssertAllLinesMatchFormat(outputPath);
    }

    public static IEnumerable<IFileWriter> FileWriterDataSource()
    {
        yield return new StreamFileWriter(new RandomLineGenerator());
        yield return new StreamFileWriter(new CachedWordsLineGenerator());
        yield return new BufferedFileWriter(new SpanLineGenerator());
        yield return new BufferedFileWriter(new CachedWordsLineGenerator());
    }
}
