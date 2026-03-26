namespace Practice.FileSort.Tests.Tools;

public class TestDataBuilder
{
    private List<string> Lines { get; } = new();

    public TestDataBuilder AddLine(long number, string text)
    {
        Lines.Add($"{number}. {text}");

        return this;
    }

    public TestDataBuilder AddLines(params (int Number, string Text)[] entries)
    {
        foreach (var (number, text) in entries)
            Lines.Add($"{number}. {text}");

        return this;
    }

    public string[] Build() => Lines.ToArray();

    /// <summary>
    /// Writes all lines to the specified file.
    /// </summary>
    /// <param name="filePath">The path of the file to which the lines will be written. Cannot be null or empty.</param>
    /// <returns>The task result contains the number of lines written to the file.</returns>
    public async Task<int> WriteToFile(string filePath)
    {
        await File.WriteAllLinesAsync(filePath, Lines);

        return Lines.Count;
    }
}
