namespace Practice.FileSort.FileGenerator;

using System.Text;

public class TestFileGenerator
{
    private Random Random { get; } = new();

    public void Generate(string outputPath, double targetSizeMb)
    {
        ValidateInput(outputPath, targetSizeMb);

        if (targetSizeMb > 5)
            throw new NotImplementedException("Yeah, no! Not yet!");

        var targetSizeBytes = (long)(targetSizeMb * 1024 * 1024);
        var currentSizeBytes = 0L;

        using var fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536);
        using var writer = new StreamWriter(fileStream, Encoding.UTF8, 65536);

        while (currentSizeBytes < targetSizeBytes)
        {
            var number = Random.Next(1, int.MaxValue);
            var text = GenerateRandomString();
            var line = $"{number}. {text}";

            writer.WriteLine(line);
            currentSizeBytes += Encoding.UTF8.GetByteCount(line) + Environment.NewLine.Length;
        }
    }

    private void ValidateInput(string outputPath, double targetSizeMb)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
            throw new ArgumentException("Output path cannot be null or empty", nameof(outputPath));

        if (targetSizeMb <= 0)
            throw new ArgumentException("Target size must be positive", nameof(targetSizeMb));
    }

    private string GenerateRandomString()
    {
        var length = Random.Next(1, 129);
        var stringBuilder = new StringBuilder(length);

        for (var i = 0; i < length; i++)
        {
            var character = (char)Random.Next(32, 127);
            stringBuilder.Append(character);
        }

        return stringBuilder.ToString();
    }
}
