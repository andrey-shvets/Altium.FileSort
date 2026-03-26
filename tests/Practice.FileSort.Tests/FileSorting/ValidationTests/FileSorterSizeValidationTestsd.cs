using Practice.FileSort.Abstractions;
using Practice.FileSort.FileSorting;

namespace Practice.FileSort.Tests.FileSorting.ValidationTests;

public class FileSorterSizeValidationTestsd : FileSorterBase
{
    protected FileSorter Sorter { get; private set; } = null!;

    [Before(Test)]
    public async Task SetUp()
    {
        Sorter = new FileSorter(Configuration);

        await Task.CompletedTask;
    }

    [Test]
    public async Task SortFile_EmptyFile_InvalidOperationException()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        await File.WriteAllTextAsync(inputPath, "");

        await Assert.That(() => Sorter.SortFile(inputPath, outputPath))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task SortFile_InsufficientDiskSpace_ThrowsIOException()
    {
        var inputPath = GenerateTestInputPath();
        var outputPath = GenerateTestOutputPath();

        // Maybe flacky because of the actual disk space available on the machine running the test
        var configuration = new LargeSortConfiguration
        {
            MaxAllowedDiskConsumptionPercent = 0.00000001
        };

        FileGenerator.Generate(inputPath, 1.Mb());

        var sorter = new FileSorter(configuration);
        var root = Path.GetPathRoot(Path.GetFullPath(outputPath))!;
        var drive = new DriveInfo(root);

        Skip.Unless(drive.IsReady, "Drive is not ready for testing.");

        await Assert.That(() => sorter.SortFile(inputPath, outputPath))
            .Throws<IOException>();
    }

    [Test]
    public async Task SortFile_DiskNotReady_ThrowsIOException()
    {
        var inputPath = GenerateTestInputPath();
        FileGenerator.Generate(inputPath, 50.Kb());

        var nonExistentRoot = "Z:\\";
        var outputPath = Path.Combine(nonExistentRoot, "output.txt");

        Skip.Unless(!DriveExists(nonExistentRoot), "Drive Z:\\ should not exist for test reliability.");

        await Assert.That(() => Sorter.SortFile(inputPath, outputPath))
            .Throws<IOException>();
    }

    private bool DriveExists(string drivePath)
    {
        try
        {
            var root = Path.GetPathRoot(drivePath);
            if (string.IsNullOrEmpty(root))
                return false;

            var drive = new DriveInfo(root);
            return drive.IsReady;
        }
        catch
        {
            return false;
        }
    }
}
