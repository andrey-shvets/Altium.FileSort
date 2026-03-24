using System.Text;
using Practice.FileSort.Abstractions;

namespace Practice.FileSort.FileGenerator.Generators;

public class StreamFileWriter : IFileWriter
{
    private ILineGenerator LineGenerator { get; }

    public StreamFileWriter(ILineGenerator lineGenerator)
    {
        LineGenerator = lineGenerator;
    }

    public void WriteFile(string outputPath, FileSize targetFileSize)
    {
        var targetSizeBytes = (long)targetFileSize.Bytes;
        var currentSizeBytes = 0L;

        using var fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536);
        using var writer = new StreamWriter(fileStream, Encoding.UTF8, 65536);

        while (currentSizeBytes < targetSizeBytes)
        {
            var line = LineGenerator.GenerateLine();
            writer.WriteLine(line);
            currentSizeBytes += Encoding.UTF8.GetByteCount(line) + Environment.NewLine.Length;
        }
    }
}
