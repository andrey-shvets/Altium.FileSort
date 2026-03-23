namespace Practice.FileSort.Tests.FileGenerator;

public class TestFileGeneratorValidationTests : TestFileGeneratorBase
{
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    public async Task Generate_NoOutputPath_ThrowsArgumentException(string? outputPath)
    {
        await Assert.That(() => Generator.Generate(outputPath, 1.0f))
            .Throws<ArgumentException>();
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(-10.5)]
    public async Task Generate_InvalidTargetSize_ThrowsArgumentException(float targetSizeMb)
    {
        var outputPath = GenerateTestFilePath();

        await Assert.That(() => Generator.Generate(outputPath, targetSizeMb))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task Generate_TargetSizeExceedsMaxAllowed_ThrowsArgumentOutOfRangeException()
    {
        var outputPath = GenerateTestFilePath();
        var exceedsMax = Configuration.MaxAllowedFileSize.Megabytes + 0.1f;

        await Assert.That(() => Generator.Generate(outputPath, exceedsMax))
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task Generate_OutputPathWithInvalidCharacters_ThrowsArgumentException()
    {
        var invalidPath = Path.Combine(SharedTestData.BaseTestFolder, "test<>|?.txt");

        await Assert.That(() => Generator.Generate(invalidPath, 1.0f))
            .Throws<ArgumentException>();
    }

    [Test]
    [Skip("Ignore the test that creates read-only file.")]
    public async Task Generate_ReadOnlyFile_ThrowsUnauthorizedAccessException()
    {
        var outputPath = Path.Combine(SharedTestData.BaseTestFolder, $"readonly_{Guid.NewGuid()}.txt");

        File.WriteAllText(outputPath, "test");

        var fileInfo = new FileInfo(outputPath)
        {
            IsReadOnly = true
        };

        try
        {
            await Assert.That(() => Generator.Generate(outputPath, 1.0f))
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
        var readOnlyDir = Path.Combine(SharedTestData.BaseTestFolder, $"readonly_{Guid.NewGuid()}");
        Directory.CreateDirectory(readOnlyDir);

        var directoryInfo = new DirectoryInfo(readOnlyDir);
        directoryInfo.Attributes |= FileAttributes.ReadOnly;

        var outputPath = Path.Combine(readOnlyDir, "test.txt");

        try
        {
            await Assert.That(() => Generator.Generate(outputPath, 1.0f))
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
