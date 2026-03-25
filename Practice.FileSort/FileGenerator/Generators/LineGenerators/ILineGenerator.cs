namespace Practice.FileSort.FileGenerator.Generators.LineGenerators;

public interface ILineGenerator
{
    string GenerateLine();

    int GenerateLine(Span<byte> buffer);
}
