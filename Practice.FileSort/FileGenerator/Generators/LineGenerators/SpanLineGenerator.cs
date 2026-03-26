using System.Text;
using static Practice.FileSort.FileGenerator.Generators.LineGenerators.ILineGenerator;

namespace Practice.FileSort.FileGenerator.Generators.LineGenerators;

public class SpanLineGenerator : ILineGenerator
{
    private const string AllLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz ";
    private Random Random { get; } = new();

    public string GenerateLine()
    {
        Span<byte> buffer = stackalloc byte[256];
        var written = GenerateLine(buffer);
        return Encoding.UTF8.GetString(buffer[..written]);
    }

    public int GenerateLine(Span<byte> buffer)
    {
        var number = Random.Next(1, 10000);
        var numberLength = GetDigitCount(number);
        var textLength = Random.Next(1, MaxStringLength + 1);
        var totalLength = numberLength + 2 + textLength;

        Span<char> charBuffer = stackalloc char[totalLength];

        number.TryFormat(charBuffer, out var written);
        charBuffer[written] = '.';
        charBuffer[written + 1] = ' ';

        var textSpan = charBuffer.Slice(written + 2);

        for (var i = 0; i < textLength; i++)
            textSpan[i] = AllLetters[Random.Next(AllLetters.Length)];

        return Encoding.UTF8.GetBytes(charBuffer, buffer);
    }

    private static int GetDigitCount(int number)
    {
        if (number == 0)
            return 1;

        return (int)Math.Floor(Math.Log10(number)) + 1;
    }
}
