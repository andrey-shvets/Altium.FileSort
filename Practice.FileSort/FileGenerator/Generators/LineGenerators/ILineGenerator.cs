namespace Practice.FileSort.FileGenerator.Generators.LineGenerators;

public interface ILineGenerator
{
    const int MaxStringLength = 64;

    string GenerateLine();

    int GenerateLine(Span<byte> buffer);
}
