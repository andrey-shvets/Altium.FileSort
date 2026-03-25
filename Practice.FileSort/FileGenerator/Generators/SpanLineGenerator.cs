namespace Practice.FileSort.FileGenerator.Generators;

public class SpanLineGenerator : ILineGenerator
{
    private const string AllLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz ";

    private Random Random { get; } = new();

    public string GenerateLine()
    {
        var number = Random.Next(1, 10000);
        var numberLength = GetDigitCount(number);
        var textLength = Random.Next(1, 65);
        var totalLength = numberLength + 2 + textLength;

        Span<char> buffer = stackalloc char[totalLength];

        number.TryFormat(buffer, out var written);
        buffer[written] = '.';
        buffer[written + 1] = ' ';

        var textSpan = buffer.Slice(written + 2);
        for (var i = 0; i < textLength; i++)
            textSpan[i] = AllLetters[Random.Next(AllLetters.Length)];

        return new string(buffer);
    }

    private static int GetDigitCount(int number)
    {
        if (number == 0)
            return 1;

        return (int)Math.Floor(Math.Log10(number)) + 1;
    }
}
