namespace Practice.FileSort.Tests;

public class FileSizeTests
{
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(-100.5f)]
    public async Task Constructor_NonPositiveValue_ThrowsArgumentOutOfRangeException(float value)
    {
        await Assert.That(() => FileSize.FromMegabytes(value))
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    [Arguments(0.999f, FileSizeUnit.Bytes)]
    [Arguments(0.999f / 1024, FileSizeUnit.KB)]
    [Arguments(0.999f / (1024 * 1024), FileSizeUnit.MB)]
    [Arguments(0.999f / (1024 * 1024 * 1024), FileSizeUnit.GB)]
    public async Task Constructor_SizeSmallerThanOneByte_ThrowsArgumentOutOfRangeException(float value, FileSizeUnit unit)
    {
        await Assert.That(() => new FileSize(value, unit))
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task Constructor_ValidValue_CreatesInstance()
    {
        var fileSize = FileSize.FromMegabytes(100);

        await Assert.That(fileSize.Value).IsEqualTo(100);
        await Assert.That(fileSize.Unit).IsEqualTo(FileSizeUnit.MB);
    }

    [Test]
    public async Task FromMethods_CreateInstancesWithCorrectUnitAndValue_ReturnsExpectedFileSize()
    {
        var fromBytes = FileSize.FromBytes(1024);
        await Assert.That(fromBytes.Value).IsEqualTo(1024);
        await Assert.That(fromBytes.Unit).IsEqualTo(FileSizeUnit.Bytes);

        var fromKilobytes = FileSize.FromKilobytes(1);
        await Assert.That(fromKilobytes.Value).IsEqualTo(1);
        await Assert.That(fromKilobytes.Unit).IsEqualTo(FileSizeUnit.KB);

        var fromMegabytes = FileSize.FromMegabytes(1);
        await Assert.That(fromMegabytes.Value).IsEqualTo(1);
        await Assert.That(fromMegabytes.Unit).IsEqualTo(FileSizeUnit.MB);

        var fromGigabytes = FileSize.FromGigabytes(1);
        await Assert.That(fromGigabytes.Value).IsEqualTo(1);
        await Assert.That(fromGigabytes.Unit).IsEqualTo(FileSizeUnit.GB);
    }

    [Test]
    public async Task ToBytes_ConvertsFromAllUnits_ReturnsCorrectValues()
    {
        await Assert.That(FileSize.FromBytes(1024).Bytes).IsEqualTo(1024);
        await Assert.That(FileSize.FromKilobytes(1).Bytes).IsEqualTo(1024);
        await Assert.That(FileSize.FromMegabytes(1).Bytes).IsEqualTo(1024 * 1024);
        await Assert.That(FileSize.FromGigabytes(1).Bytes).IsEqualTo(1024 * 1024 * 1024);
    }

    [Test]
    public async Task ToKilobytes_ConvertsFromAllUnits_ReturnsCorrectValues()
    {
        await Assert.That(FileSize.FromBytes(1024).Kilobytes).IsEqualTo(1);
        await Assert.That(FileSize.FromKilobytes(1).Kilobytes).IsEqualTo(1);
        await Assert.That(FileSize.FromMegabytes(1).Kilobytes).IsEqualTo(1024);
        await Assert.That(FileSize.FromGigabytes(1).Kilobytes).IsEqualTo(1024 * 1024);
    }

    [Test]
    public async Task ToMegabytes_ConvertsFromAllUnits_ReturnsCorrectValues()
    {
        await Assert.That(FileSize.FromBytes(1024 * 1024).Megabytes).IsEqualTo(1);
        await Assert.That(FileSize.FromKilobytes(1024).Megabytes).IsEqualTo(1);
        await Assert.That(FileSize.FromMegabytes(1).Megabytes).IsEqualTo(1);
        await Assert.That(FileSize.FromGigabytes(1).Megabytes).IsEqualTo(1024);
    }

    [Test]
    public async Task ToGigabytes_ConvertsFromAllUnits_ReturnsCorrectValues()
    {
        await Assert.That(FileSize.FromBytes(1024 * 1024 * 1024).Gigabytes).IsEqualTo(1);
        await Assert.That(FileSize.FromKilobytes(1024 * 1024).Gigabytes).IsEqualTo(1);
        await Assert.That(FileSize.FromMegabytes(1024).Gigabytes).IsEqualTo(1);
        await Assert.That(FileSize.FromGigabytes(1).Gigabytes).IsEqualTo(1);
    }

    [Test]
    public async Task Equals_SameAndDifferentValuesAcrossUnits_ReturnsExpectedResult()
    {
        var baseSizeMb = FileSize.FromMegabytes(1);
        var sameSizeMb = FileSize.FromMegabytes(1);
        var equivalentSizeKb = FileSize.FromKilobytes(1024);
        var equivalentSizeBytes = FileSize.FromBytes(1024 * 1024);
        var equivalentSizeGb = FileSize.FromGigabytes(0.0009765625f);
        var differentSizeMb = FileSize.FromMegabytes(2);

        await Assert.That(baseSizeMb.Equals(sameSizeMb)).IsTrue();
        await Assert.That(baseSizeMb.Equals(equivalentSizeKb)).IsTrue();
        await Assert.That(baseSizeMb.Equals(equivalentSizeBytes)).IsTrue();
        await Assert.That(baseSizeMb.Equals(equivalentSizeGb)).IsTrue();
        await Assert.That(baseSizeMb.Equals(differentSizeMb)).IsFalse();
        await Assert.That(baseSizeMb.Equals(null)).IsFalse();
    }

    [Test]
    public async Task GreaterThan_ComparingDifferentSizesAndUnits_ReturnsExpectedResult()
    {
        var smallerSizeMb = FileSize.FromMegabytes(1);
        var largerSizeMb = FileSize.FromMegabytes(2);
        var smallerSizeKb = FileSize.FromKilobytes(512);

        await Assert.That(largerSizeMb > smallerSizeMb).IsTrue();
        await Assert.That(smallerSizeMb > largerSizeMb).IsFalse();
        await Assert.That(smallerSizeMb > smallerSizeKb).IsTrue();
    }

    [Test]
    public async Task LessThan_ComparingDifferentSizesAndUnits_ReturnsExpectedResult()
    {
        var smallerSizeMb = FileSize.FromMegabytes(1);
        var largerSizeMb = FileSize.FromMegabytes(2);
        var largerSizeKb = FileSize.FromKilobytes(2048);

        await Assert.That(smallerSizeMb < largerSizeMb).IsTrue();
        await Assert.That(largerSizeMb < smallerSizeMb).IsFalse();
        await Assert.That(smallerSizeMb < largerSizeKb).IsTrue();
    }

    [Test]
    public async Task GreaterThanOrEqual_ComparingEqualAndDifferentSizes_ReturnsExpectedResult()
    {
        var baseSizeMb = FileSize.FromMegabytes(1);
        var sameSizeMb = FileSize.FromMegabytes(1);
        var largerSizeMb = FileSize.FromMegabytes(2);
        var smallerSizeKb = FileSize.FromKilobytes(512);

        await Assert.That(baseSizeMb >= sameSizeMb).IsTrue();
        await Assert.That(largerSizeMb >= baseSizeMb).IsTrue();
        await Assert.That(baseSizeMb >= smallerSizeKb).IsTrue();
        await Assert.That(smallerSizeKb >= baseSizeMb).IsFalse();
    }

    [Test]
    public async Task LessThanOrEqual_ComparingEqualAndDifferentSizes_ReturnsExpectedResult()
    {
        var baseSizeMb = FileSize.FromMegabytes(1);
        var sameSizeMb = FileSize.FromMegabytes(1);
        var largerSizeMb = FileSize.FromMegabytes(2);
        var smallerSizeKb = FileSize.FromKilobytes(512);

        await Assert.That(baseSizeMb <= sameSizeMb).IsTrue();
        await Assert.That(baseSizeMb <= largerSizeMb).IsTrue();
        await Assert.That(smallerSizeKb <= baseSizeMb).IsTrue();
        await Assert.That(largerSizeMb <= baseSizeMb).IsFalse();
    }

    [Test]
    [Arguments(1, FileSizeUnit.Bytes)]
    [Arguments(123.4, FileSizeUnit.KB)]
    [Arguments(1234, FileSizeUnit.MB)]
    [Arguments(0.0009765625f, FileSizeUnit.GB)]
    public async Task GetHashCode_EqualObjectsInSameUnits_ReturnsDifferentHashCode(float value, FileSizeUnit unit)
    {
        var baseSize = new FileSize(value, unit);
        var sameSize = new FileSize(value, unit);

        await Assert.That(baseSize.GetHashCode()).IsEqualTo(sameSize.GetHashCode());
    }

    [Test]
    public async Task GetHashCode_EqualObjectsInDifferentUnits_ReturnsDifferentHashCode()
    {
        var sizeMb = FileSize.FromMegabytes(1);
        var sizeKb = FileSize.FromKilobytes(1024);
        var sizeBytes = FileSize.FromBytes(1024 * 1024);
        var sizeGb = FileSize.FromGigabytes(0.0009765625f);

        await Assert.That(sizeMb.GetHashCode()).IsNotEqualTo(sizeKb.GetHashCode());
        await Assert.That(sizeMb.GetHashCode()).IsNotEqualTo(sizeBytes.GetHashCode());
        await Assert.That(sizeMb.GetHashCode()).IsNotEqualTo(sizeGb.GetHashCode());
    }
}
