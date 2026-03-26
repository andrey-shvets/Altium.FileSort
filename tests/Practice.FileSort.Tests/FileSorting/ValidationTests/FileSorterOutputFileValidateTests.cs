using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting;
using static Practice.FileSort.Tests.Tools.TestTools;

namespace Practice.FileSort.Tests.FileSorting.ValidationTests;

public class FileSorterOutputFileValidateTests : FileSorterBase
{
    protected FileSorter Sorter { get; private set; } = null!;

    [Before(Test)]
    public async Task SetUp()
    {
        Sorter = new FileSorter(Configuration);

        await Task.CompletedTask;
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    public async Task SortFile_OutputFilePathNullOrEmpty_ThrowsArgumentException(string? outputFilePath)
    {
        var inputPath = GenerateTestInputPath();
        FileGenerator.Generate(inputPath, 50.Kb());

        await Assert.That(() => Sorter.SortFile(inputPath, outputFilePath!))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task SortFile_OutputFilePathWithInvalidCharacters_ThrowsArgumentException()
    {
        var inputPath = GenerateTestInputPath();
        var invalidOutputPath = Path.Combine(TestBaseFolder, "output<>|?.txt");

        FileGenerator.Generate(inputPath, 50.Kb());

        await Assert.That(() => Sorter.SortFile(inputPath, invalidOutputPath))
            .Throws<ArgumentException>();
    }

    [Test]
    [Skip("Ignore the test that requires read-only directory permissions.")]
    public async Task SortFile_OutputDirectoryNotWritable_ThrowsUnauthorizedAccessException()
    {
        var readOnlyDir = Path.Combine(TestBaseFolder, $"readonly_{GenerateUniqueString()}");

        Directory.CreateDirectory(readOnlyDir);

        var inputPath = GenerateTestInputPath();
        var outputPath = Path.Combine(readOnlyDir, "output.txt");

        FileGenerator.Generate(inputPath, 50.Kb());

        var directoryInfo = new DirectoryInfo(readOnlyDir);
        directoryInfo.Attributes |= FileAttributes.ReadOnly;

        try
        {
            await Assert.That(() => Sorter.SortFile(inputPath, outputPath))
                .Throws<UnauthorizedAccessException>();
        }
        finally
        {
            directoryInfo.Attributes &= ~FileAttributes.ReadOnly;
            Directory.Delete(readOnlyDir, true);
        }
    }

    [Test]
    [Skip("Ignore the test that requires read-only file permissions.")]
    public async Task SortFile_OutputFileReadOnly_ThrowsUnauthorizedAccessException()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        FileGenerator.Generate(inputPath, 50.Kb());
        await File.WriteAllTextAsync(outputPath, "read only output file");

        var fileInfo = new FileInfo(outputPath)
        {
            IsReadOnly = true
        };

        try
        {
            await Assert.That(() => Sorter.SortFile(inputPath, outputPath))
                .Throws<UnauthorizedAccessException>();
        }
        finally
        {
            fileInfo.IsReadOnly = false;
            File.Delete(outputPath);
        }
    }

    [Test]
    public async Task SortFile_CanOverwriteExistingOutputFile()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await File.WriteAllTextAsync(inputPath, "1. new content");
        await File.WriteAllTextAsync(outputPath, "old content");

        await Sorter.SortFile(inputPath, outputPath);

        var content = await File.ReadAllTextAsync(outputPath);
        await Assert.That(content.Contains("new content")).IsTrue();
    }

    [Test]
    public async Task SortFile_CreatesOutputDirectoryIfNotExists()
    {
        var inputPath = GenerateTestInputPath();
        var nestedOutputPath = Path.Combine(TestBaseFolder, "nested", $"{GenerateUniqueString()}", "output.txt");

        FileGenerator.Generate(inputPath, 50.Kb());

        await Sorter.SortFile(inputPath, nestedOutputPath);

        await Assert.That(File.Exists(nestedOutputPath)).IsTrue();
    }
}
