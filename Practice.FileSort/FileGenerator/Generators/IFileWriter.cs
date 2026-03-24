using Practice.FileSort.Abstractions;

namespace Practice.FileSort.FileGenerator.Generators
{
    public interface IFileWriter
    {
        void WriteFile(string outputPath, FileSize targetFileSize);
    }
}
