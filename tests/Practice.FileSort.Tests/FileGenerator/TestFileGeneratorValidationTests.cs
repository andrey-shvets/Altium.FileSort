using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using static Practice.FileSort.Tests.Tools.TestTools;

namespace Practice.FileSort.Tests.FileGenerator;

public class TestFileGeneratorValidationTests : TestFileGeneratorBase
{
    protected TestFileGenerator Generator { get; private set; } = null!;

    [Before(Test)]
    public async Task SetUp()
    {
        Generator = new TestFileGenerator(Configuration);

        await Task.CompletedTask;
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    public async Task Generate_NoOutputPath_ThrowsArgumentException(string? outputPath)
    {
        await Assert.That(() => Generator.Generate(outputPath, 1.0))
            .Throws<ArgumentException>();
    }

    [Test]
    [Arguments(-1)]
    [Arguments(-10.5)]
    [Arguments(long.MinValue)]
    public async Task Generate_NegativeTargetFileSize_ThrowsArgumentOutOfRangeException(double targetSizeMb)
    {
        var outputPath = GenerateTestFilePath();

        await Assert.That(() => Generator.Generate(outputPath, targetSizeMb))
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    [Arguments(0, FileSizeUnit.Bytes)]
    [Arguments(0.999, FileSizeUnit.Bytes)]
    [Arguments(0.999 / 1024, FileSizeUnit.KB)]
    [Arguments(0.999 / (1024 * 1024), FileSizeUnit.MB)]
    [Arguments(0.999 / (1024 * 1024 * 1024), FileSizeUnit.GB)]
    public async Task Generate_TargetSizeSmallerThanOneByte_ThrowsInvalidOperationException(double value, FileSizeUnit unit)
    {
        var outputPath = GenerateTestFilePath();

        await Assert.That(() => Generator.Generate(outputPath, new FileSize(value, unit)))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task Generate_TargetSizeExceedsMaxAllowed_ThrowsArgumentOutOfRangeException()
    {
        var outputPath = GenerateTestFilePath();
        var exceedsMax = Configuration.MaxAllowedFileSize.Megabytes + 0.1;

        await Assert.That(() => Generator.Generate(outputPath, exceedsMax))
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task Generate_TargetSizeExceedsConfiguredDiskUsagePercent_ThrowsIOException()
    {
        var outputPath = GenerateTestFilePath();

        var configuration = new LargeSortConfiguration
        {
            MaxAllowedDiskConsumptionPercent = 0.01
        };

        var generator = new TestFileGenerator(configuration);

        var root = Path.GetPathRoot(Path.GetFullPath(outputPath))!;
        var drive = new DriveInfo(root);
        var availableBytes = drive.AvailableFreeSpace;

        Skip.Unless(drive.IsReady, "Drive is not ready for testing.");
        Skip.Unless(availableBytes > 100 * 1024 * 1024, "Not enough disk space for a reliable test.");

        var allowedPrecent = configuration.MaxAllowedDiskConsumptionPercent * 0.01;
        var targetBytes = availableBytes * allowedPrecent + 1024; // 0.01% + 1024 bytes
        var targetFileSize = targetBytes.Bytes().Megabytes;

        await Assert.That(() => generator.Generate(outputPath, targetFileSize))
            .Throws<IOException>();
    }

    [Test]
    public async Task Generate_OutputPathWithInvalidCharacters_ThrowsArgumentException()
    {
        var invalidPath = Path.Combine(SharedTestData.BaseTestFolder, "test<>|?.txt");

        await Assert.That(() => Generator.Generate(invalidPath, 1.0))
            .Throws<ArgumentException>();
    }

    [Test]
    [Skip("Ignore the test that creates read-only file.")]
    public async Task Generate_ReadOnlyFile_ThrowsUnauthorizedAccessException()
    {
        var outputPath = Path.Combine(SharedTestData.BaseTestFolder, $"readonly_{GenerateUniqueString()}.txt");

        File.WriteAllText(outputPath, "test");

        var fileInfo = new FileInfo(outputPath)
        {
            IsReadOnly = true
        };

        try
        {
            await Assert.That(() => Generator.Generate(outputPath, 1.0))
                .Throws<UnauthorizedAccessException>()
                .Because("Cannot overwrite read-only file");
        }
        finally
        {
            fileInfo.IsReadOnly = false;
            File.Delete(outputPath);
        }
    }

    [Test]
    [Skip("Ignore the test that creates read-only folder.")]
    public async Task Generate_ReadOnlyDirectory_ThrowsUnauthorizedAccessException()
    {
        var readOnlyDir = Path.Combine(SharedTestData.BaseTestFolder, $"readonly_{GenerateUniqueString()}");
        Directory.CreateDirectory(readOnlyDir);

        var directoryInfo = new DirectoryInfo(readOnlyDir);
        directoryInfo.Attributes |= FileAttributes.ReadOnly;

        var outputPath = Path.Combine(readOnlyDir, "test.txt");

        try
        {
            await Assert.That(() => Generator.Generate(outputPath, 1.0))
                .Throws<UnauthorizedAccessException>()
                .Because("No write permission for directory");
        }
        finally
        {
            directoryInfo.Attributes &= ~FileAttributes.ReadOnly;
            Directory.Delete(readOnlyDir, true);
        }
    }
}
