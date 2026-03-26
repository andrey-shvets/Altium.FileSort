using Practice.FileSort.Abstractions;

namespace Practice.FileSort.FileGenerator.Generators.FileWriters
{
    public interface IFileWriter
    {
        void CreateFile(string outputPath, FileSize targetFileSize);
    }
}
