using System.Text.RegularExpressions;
using Bogus;

namespace Practice.FileSort.FileGenerator.Generators;

public class CachedWordsLineGenerator : ILineGenerator
{
    private const int PrecomputedWordsCount = 5000;
    private static readonly Regex WordSplitRegex = new(@"\s+", RegexOptions.Compiled);

    private static readonly string[] PrecomputedWords;
    private Random Random { get; } = new();

    static CachedWordsLineGenerator()
    {
        var faker = new Faker();
        var wordSet = new HashSet<string>();
        var previousSize = 0;

        while (wordSet.Count < PrecomputedWordsCount)
        {
            var sentence = faker.Random.Words(100);
            var words = WordSplitRegex.Split(sentence);

            foreach (var word in words)
                wordSet.Add(word);

            if (previousSize == wordSet.Count)
                break;

            previousSize = wordSet.Count;
        }

        PrecomputedWords = wordSet.ToArray();
    }

    public string GenerateLine()
    {
        var number = Random.Next(1, 10000);
        var numberLength = GetDigitCount(number);
        var targetTextLength = Random.Next(1, 65);

        var estimatedLength = numberLength + 2 + targetTextLength + 50;
        Span<char> buffer = stackalloc char[estimatedLength];

        number.TryFormat(buffer, out var written);
        buffer[written] = '.';

        var textStart = written + 1;
        var currentPos = textStart;

        while (currentPos - textStart < targetTextLength)
        {
            buffer[currentPos] = ' ';
            currentPos++;

            var word = PrecomputedWords[Random.Next(PrecomputedWords.Length)].AsSpan();
            word.CopyTo(buffer.Slice(currentPos));
            currentPos += word.Length;
        }

        return new string(buffer.Slice(0, currentPos));
    }

    private static int GetDigitCount(int number)
    {
        if (number == 0)
            return 1;

        return (int)Math.Floor(Math.Log10(number)) + 1;
    }
}
