using System.Text;

namespace Practice.FileSort.FileGenerator.Generators;

public class RandomLineGenerator : ILineGenerator
{
    private Random Random { get; } = new();

    public string GenerateLine()
    {
        var number = Random.Next(1, int.MaxValue);
        var text = GenerateRandomString();
        return $"{number}. {text}";
    }

    private string GenerateRandomString()
    {
        var length = Random.Next(1, 129);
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
