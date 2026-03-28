using System.Buffers;

namespace Practice.FileSort.Tools;

public static class FileSortUtilities
{
    public static string FormatElapsedTime(TimeSpan elapsed)
    {
        if (elapsed.TotalHours >= 1)
            return elapsed.ToString(@"hh\:mm\:ss");

        if (elapsed.TotalMinutes >= 1)
            return elapsed.ToString(@"mm\:ss");

        return elapsed.ToString(@"ss\.fff") + " s";
    }

    public static void EnsureDirectoryExists(string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
    }

    public static string GenerateTempFolderPath()
        => Path.Combine(Path.GetTempPath(), $"FileSort_{DateTime.UtcNow:yyyyMMdd_HHmmss}");

    public static bool TryDeleteDirectory(string directoryPath)
    {
        try
        {
            if (Directory.Exists(directoryPath))
                Directory.Delete(directoryPath, true);

            return true;
        }
        catch
        {
        }

        return false;
    }

    /// <summary>
    /// Reads the next line from the buffer, without its line ending.
    /// </summary>
    /// <remarks>
    /// When <paramref name="isFinalBuffer"/> is true, the input has no more data,
    /// so the remaining bytes are the last line even without a trailing newline.
    /// A trailing carriage return is removed from that line too.
    /// </remarks>
    public static bool TryReadLine(ref ReadOnlySequence<byte> buffer, bool isFinalBuffer, out ReadOnlySequence<byte> line)
    {
        var reader = new SequenceReader<byte>(buffer);

        if (reader.TryReadTo(out line, (byte)'\n', advancePastDelimiter: true))
        {
            buffer = buffer.Slice(reader.Position);
        }
        else if (isFinalBuffer && !buffer.IsEmpty)
        {
            line = buffer;
            buffer = buffer.Slice(buffer.End);
        }
        else
        {
            line = default;
            return false;
        }

        if (!line.IsEmpty && line.Slice(line.Length - 1).FirstSpan[0] == (byte)'\r')
            line = line.Slice(0, line.Length - 1);

        return true;
    }
}
