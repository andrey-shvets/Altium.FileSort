using System.Text;
using System.Text.RegularExpressions;
using Bogus;
using static Practice.FileSort.FileGenerator.Generators.LineGenerators.ILineGenerator;

namespace Practice.FileSort.FileGenerator.Generators.LineGenerators;

public class CachedWordsLineGenerator : ILineGenerator
{
    private const int PrecomputedWordsCount = 1500;
    private static readonly Regex CleanWordSplitRegex = new(@"(?<!\p{L})\d+(?!\p{L})|\s+|(?<!\p{L})-|-(?!\p{L})|[^\p{L}\d\-\s]+", RegexOptions.Compiled);
    private static readonly byte[][] PrecomputedWordBytes;
    private static readonly byte[] NewLineBytes = Encoding.UTF8.GetBytes(Environment.NewLine);
    private Random Random { get; } = new();

    static CachedWordsLineGenerator()
    {
        var faker = new Faker();
        var wordSet = new HashSet<string>();
        var previousSize = 0;

        while (wordSet.Count < PrecomputedWordsCount)
        {
            var sentence = faker.Random.Words(100);
            var words = CleanWordSplitRegex.Split(sentence);

            foreach (var word in words)
                wordSet.Add(word);

            if (previousSize == wordSet.Count)
                break;

            previousSize = wordSet.Count;
        }

        wordSet.Remove("");

        PrecomputedWordBytes = wordSet.Select(Encoding.UTF8.GetBytes).ToArray();
    }

    public string GenerateLine()
    {
        Span<byte> buffer = stackalloc byte[256];
        var written = GenerateLine(buffer);
        return Encoding.UTF8.GetString(buffer[..written]);
    }

    public int GenerateLine(Span<byte> buffer)
    {
        var number = Random.Next(1, 10000);
        var targetTextLength = Random.Next(1, MaxStringLength + 1);

        var position = WriteNumber(buffer, number);
        buffer[position++] = (byte)'.';

        var textStart = position;

        while (position - textStart < targetTextLength)
        {
            buffer[position++] = (byte)' ';

            var wordBytes = PrecomputedWordBytes[Random.Next(PrecomputedWordBytes.Length)];
            wordBytes.CopyTo(buffer[position..]);
            position += wordBytes.Length;
        }

        return position;
    }

    private static int WriteNumber(Span<byte> buffer, int number)
    {
        var digitCount = GetDigitCount(number);
        var position = digitCount - 1;

        while (number > 0)
        {
            buffer[position--] = (byte)('0' + number % 10);
            number /= 10;
        }

        return digitCount;
    }

    private static int GetDigitCount(int number) => number switch
    {
        < 10 => 1,
        < 100 => 2,
        < 1000 => 3,
        < 10000 => 4,
        _ => (int)Math.Floor(Math.Log10(number)) + 1
    };
}
