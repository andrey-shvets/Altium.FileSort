using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting;

namespace Practice.FileSort.Tests.FileSorting.ValidationTests;

public class FileSorterInputFileValidateTests : FileSorterBase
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
    public async Task SortFile_InputFilePathNullOrEmpty_ThrowsArgumentException(string? inputFilePath)
    {
        var outputPath = GenerateTestOutputPath();

        await Assert.That(() => Sorter.SortFile(inputFilePath!, outputPath))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task SortFile_InputFilePathWithInvalidCharacters_ThrowsArgumentException()
    {
        var invalidInputPath = Path.Combine(TestBaseFolder, "input<>|?.txt");
        var outputPath = GenerateTestOutputPath();

        await Assert.That(() => Sorter.SortFile(invalidInputPath, outputPath))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task SortFile_InputFileDoesNotExist_ThrowsFileNotFoundException()
    {
        var nonexistentInputPath = Path.Combine(TestBaseFolder, "nonexistent_input.txt");
        var outputPath = GenerateTestOutputPath();

        await Assert.That(() => Sorter.SortFile(nonexistentInputPath, outputPath))
            .Throws<FileNotFoundException>();
    }

    [Test]
    public async Task SortFile_InputFileSizeExceedsMaximum_ThrowsInvalidOperationException()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await File.WriteAllTextAsync(inputPath, "1. test");

        var configuration = new LargeSortConfiguration
        {
            MaxAllowedFileSize = FileSize.FromBytes(1)
        };

        var sorter = new FileSorter(configuration);

        await Assert.That(() => sorter.SortFile(inputPath, outputPath))
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    [Skip("Ignore the test that requires read-only file permissions.")]
    public async Task SortFile_InputFileNotReadable_ThrowsUnauthorizedAccessException()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await File.WriteAllTextAsync(inputPath, "1. test");

        var fileInfo = new FileInfo(inputPath)
        {
            IsReadOnly = true
        };

        try
        {
            await Assert.That(() => Sorter.SortFile(inputPath, outputPath))
                .Throws<UnauthorizedAccessException>()
                .Because("No read permission for input file");
        }
        finally
        {
            fileInfo.IsReadOnly = false;
            File.Delete(inputPath);
        }
    }
}
