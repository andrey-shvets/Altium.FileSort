namespace Practice.FileSort.FileSorting.SortingStrategies;

public interface ISorting
{
    Task Sort(string inputFilePath, string outputFilePath);
}
