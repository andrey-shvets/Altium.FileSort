using System.Text;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator.Generators.LineGenerators;

namespace Practice.FileSort.FileGenerator.Generators.FileWriters;

public class StreamFileWriter : IFileWriter
{
    private const int BufferSize = 65536;
    private static readonly byte[] NewLineBytes = Encoding.UTF8.GetBytes(Environment.NewLine);

    private ILineGenerator LineGenerator { get; }

    public StreamFileWriter(ILineGenerator lineGenerator)
    {
        LineGenerator = lineGenerator;
    }

    public void CreateFile(string outputPath, FileSize targetFileSize)
    {
        var targetSizeBytes = (long)targetFileSize.Bytes;
        var currentSizeBytes = 0L;

        using var fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, FileOptions.SequentialScan);

        Span<byte> lineBuffer = stackalloc byte[512];

        while (currentSizeBytes < targetSizeBytes)
        {
            var bytesWritten = LineGenerator.GenerateLine(lineBuffer);
            fileStream.Write(lineBuffer[..bytesWritten]);
            fileStream.Write(NewLineBytes);
            currentSizeBytes += bytesWritten + NewLineBytes.Length;
        }
    }
}
