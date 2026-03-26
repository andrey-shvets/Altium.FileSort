using System.Text;
using static Practice.FileSort.FileGenerator.Generators.LineGenerators.ILineGenerator;

namespace Practice.FileSort.FileGenerator.Generators.LineGenerators;

public class RandomLineGenerator : ILineGenerator
{
    private Random Random { get; } = new();

    public string GenerateLine()
    {
        var number = Random.Next(1, 10000);
        var text = GenerateRandomString();
        return $"{number}. {text}";
    }

    public int GenerateLine(Span<byte> buffer)
    {
        var line = GenerateLine();
        return Encoding.UTF8.GetBytes(line, buffer);
    }

    private string GenerateRandomString()
    {
        var length = Random.Next(1, MaxStringLength + 1);
        var stringBuilder = new StringBuilder(length);

        for (var i = 0; i < length; i++)
        {
            var character = (char)Random.Next(0, 2) == 0
                ? (char)Random.Next('A', 'Z' + 1)
                : (char)Random.Next('a', 'z' + 1);

            stringBuilder.Append(character);
        }

        return stringBuilder.ToString();
    }
}
