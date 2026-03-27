namespace Practice.FileSort.FileSorting.SortingStrategies;

public interface ISorting
{
    const int BufferSize = 256 * 1024;

    Task Sort(string inputFilePath, string outputFilePath);
}
