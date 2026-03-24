using Practice.FileSort.Abstractions;

namespace Practice.FileSort.Tests.Abstractions;

public class FileSizeTests
{
    [Test]
    public async Task Constructor_ValidValue_CreatesInstance()
    {
        var fileSize = 100.Mb();

        await Assert.That(fileSize.Value).IsEqualTo(100);
        await Assert.That(fileSize.Unit).IsEqualTo(FileSizeUnit.MB);
        await Assert.That(fileSize.Bytes).IsEqualTo(100 * 1024 * 1024);
    }

    [Test]
    public async Task FromMethods_CreateInstancesWithCorrectUnitAndValue_ReturnsExpectedFileSize()
    {
        var fromBytes = 1024.Bytes();
        await Assert.That(fromBytes.Value).IsEqualTo(1024);
        await Assert.That(fromBytes.Unit).IsEqualTo(FileSizeUnit.Bytes);
        await Assert.That(fromBytes.Bytes).IsEqualTo(1024);

        var fromKilobytes = 1.Kb();
        await Assert.That(fromKilobytes.Value).IsEqualTo(1);
        await Assert.That(fromKilobytes.Unit).IsEqualTo(FileSizeUnit.KB);
        await Assert.That(fromKilobytes.Bytes).IsEqualTo(1024);

        var fromMegabytes = 1.Mb();
        await Assert.That(fromMegabytes.Value).IsEqualTo(1);
        await Assert.That(fromMegabytes.Unit).IsEqualTo(FileSizeUnit.MB);
        await Assert.That(fromMegabytes.Bytes).IsEqualTo(1024 * 1024);

        var fromGigabytes = 1.Gb();
        await Assert.That(fromGigabytes.Value).IsEqualTo(1);
        await Assert.That(fromGigabytes.Unit).IsEqualTo(FileSizeUnit.GB);
        await Assert.That(fromGigabytes.Bytes).IsEqualTo(1024 * 1024 * 1024);
    }

    [Test]
    public async Task ToBytes_ConvertsFromAllUnits_ReturnsCorrectValues()
    {
        await Assert.That(1024.Bytes().Bytes).IsEqualTo(1024);
        await Assert.That(1.Kb().Bytes).IsEqualTo(1024);
        await Assert.That(1.Mb().Bytes).IsEqualTo(1024 * 1024);
        await Assert.That(1.Gb().Bytes).IsEqualTo(1024 * 1024 * 1024);
    }

    [Test]
    public async Task ToKilobytes_ConvertsFromAllUnits_ReturnsCorrectValues()
    {
        await Assert.That(1024.Bytes().Kilobytes).IsEqualTo(1);
        await Assert.That(1.Kb().Kilobytes).IsEqualTo(1);
        await Assert.That(1.Mb().Kilobytes).IsEqualTo(1024);
        await Assert.That(1.Gb().Kilobytes).IsEqualTo(1024 * 1024);
    }

    [Test]
    public async Task ToMegabytes_ConvertsFromAllUnits_ReturnsCorrectValues()
    {
        await Assert.That((1024 * 1024).Bytes().Megabytes).IsEqualTo(1);
        await Assert.That(1024.Kb().Megabytes).IsEqualTo(1);
        await Assert.That(1.Mb().Megabytes).IsEqualTo(1);
        await Assert.That(1.Gb().Megabytes).IsEqualTo(1024);
    }

    [Test]
    public async Task ToGigabytes_ConvertsFromAllUnits_ReturnsCorrectValues()
    {
        await Assert.That((1024 * 1024 * 1024).Bytes().Gigabytes).IsEqualTo(1);
        await Assert.That((1024 * 1024).Kb().Gigabytes).IsEqualTo(1);
        await Assert.That(1024.Mb().Gigabytes).IsEqualTo(1);
        await Assert.That(1.Gb().Gigabytes).IsEqualTo(1);
    }

    [Test]
    public async Task Equals_SameAndDifferentValuesAcrossUnits_ReturnsExpectedResult()
    {
        var baseSizeMb = 1.Mb();
        var sameSizeMb = 1.Mb();
        var equivalentSizeKb = 1024.Kb();
        var equivalentSizeBytes = (1024 * 1024).Bytes();
        var equivalentSizeGb = 0.0009765625.Gb();
        var differentSizeMb = 2.Mb();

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
        var smallerSizeMb = 1.Mb();
        var largerSizeMb = 2.Mb();
        var smallerSizeKb = 512.Kb();

        await Assert.That(largerSizeMb > smallerSizeMb).IsTrue();
        await Assert.That(smallerSizeMb > largerSizeMb).IsFalse();
        await Assert.That(smallerSizeMb > smallerSizeKb).IsTrue();
    }

    [Test]
    public async Task LessThan_ComparingDifferentSizesAndUnits_ReturnsExpectedResult()
    {
        var smallerSizeMb = 1.Mb();
        var largerSizeMb = 2.Mb();
        var largerSizeKb = 2048.Kb();

        await Assert.That(smallerSizeMb < largerSizeMb).IsTrue();
        await Assert.That(largerSizeMb < smallerSizeMb).IsFalse();
        await Assert.That(smallerSizeMb < largerSizeKb).IsTrue();
    }

    [Test]
    public async Task GreaterThanOrEqual_ComparingEqualAndDifferentSizes_ReturnsExpectedResult()
    {
        var baseSizeMb = 1.Mb();
        var sameSizeMb = 1.Mb();
        var largerSizeMb = 2.Mb();
        var smallerSizeKb = 512.Kb();

        await Assert.That(baseSizeMb >= sameSizeMb).IsTrue();
        await Assert.That(largerSizeMb >= baseSizeMb).IsTrue();
        await Assert.That(baseSizeMb >= smallerSizeKb).IsTrue();
        await Assert.That(smallerSizeKb >= baseSizeMb).IsFalse();
    }

    [Test]
    public async Task LessThanOrEqual_ComparingEqualAndDifferentSizes_ReturnsExpectedResult()
    {
        var baseSizeMb = 1.Mb();
        var sameSizeMb = 1.Mb();
        var largerSizeMb = 2.Mb();
        var smallerSizeKb = 512.Kb();

        await Assert.That(baseSizeMb <= sameSizeMb).IsTrue();
        await Assert.That(baseSizeMb <= largerSizeMb).IsTrue();
        await Assert.That(smallerSizeKb <= baseSizeMb).IsTrue();
        await Assert.That(largerSizeMb <= baseSizeMb).IsFalse();
    }

    [Test]
    [Arguments(1, FileSizeUnit.Bytes)]
    [Arguments(123.4, FileSizeUnit.KB)]
    [Arguments(1234, FileSizeUnit.MB)]
    [Arguments(0.0009765625, FileSizeUnit.GB)]
    public async Task GetHashCode_EqualObjectsInSameUnits_ReturnsSameHashCode(double value, FileSizeUnit unit)
    {
        var baseSize = new FileSize(value, unit);
        var sameSize = new FileSize(value, unit);

        await Assert.That(baseSize.GetHashCode()).IsEqualTo(sameSize.GetHashCode());
    }

    [Test]
    public async Task GetHashCode_EqualObjectsInDifferentUnits_ReturnsDifferentHashCode()
    {
        var sizeBytes = (1024 * 1024).Bytes();
        var sizeKb = 1024.Kb();
        var sizeMb = 1.Mb();
        var sizeGb = 0.0009765625.Gb();

        await Assert.That(sizeBytes.GetHashCode()).IsNotEqualTo(sizeKb.GetHashCode());
        await Assert.That(sizeBytes.GetHashCode()).IsNotEqualTo(sizeMb.GetHashCode());
        await Assert.That(sizeBytes.GetHashCode()).IsNotEqualTo(sizeGb.GetHashCode());

        await Assert.That(sizeKb.GetHashCode()).IsNotEqualTo(sizeMb.GetHashCode());
        await Assert.That(sizeKb.GetHashCode()).IsNotEqualTo(sizeGb.GetHashCode());

        await Assert.That(sizeMb.GetHashCode()).IsNotEqualTo(sizeGb.GetHashCode());
    }
}
