using System.Buffers;
using System.Text;
using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator.Generators.LineGenerators;

namespace Practice.FileSort.FileGenerator.Generators.FileWriters;

public class BufferedFileWriter : IFileWriter
{
    private const int BufferSize = 1024 * 1024;
    private const int MaxLineSize = ILineGenerator.MaxStringLength * 2;
    private static readonly byte[] NewLineBytes = Encoding.UTF8.GetBytes(Environment.NewLine);

    private ILineGenerator LineGenerator { get; }

    public BufferedFileWriter(ILineGenerator lineGenerator)
    {
        LineGenerator = lineGenerator;
    }

    public void CreateFile(string outputPath, FileSize targetFileSize)
    {
        var targetSizeBytes = (long)targetFileSize.Bytes;
        var currentSizeBytes = 0L;
        var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        var bufferPosition = 0;

        try
        {
            using var fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, FileOptions.SequentialScan);

            while (currentSizeBytes < targetSizeBytes)
            {
                if (buffer.Length - bufferPosition < MaxLineSize)
                {
                    fileStream.Write(buffer, 0, bufferPosition);
                    bufferPosition = 0;
                }

                var remainingBuffer = buffer.AsSpan(bufferPosition);
                var bytesWritten = LineGenerator.GenerateLine(remainingBuffer);

                bufferPosition += bytesWritten;

                if (buffer.Length - bufferPosition < NewLineBytes.Length)
                {
                    fileStream.Write(buffer, 0, bufferPosition);
                    bufferPosition = 0;
                }

                NewLineBytes.CopyTo(buffer.AsSpan(bufferPosition));
                bufferPosition += NewLineBytes.Length;

                currentSizeBytes += bytesWritten + NewLineBytes.Length;
            }

            if (bufferPosition > 0)
                fileStream.Write(buffer, 0, bufferPosition);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
