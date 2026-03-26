using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.Logging;

namespace Practice.FileSort.Console;

internal class Program
{
    private static void Main(string[] args)
    {
        if (args.Length < 4)
        {
            UsageManualMessage();
            return;
        }

        var command = args[0].ToLower();

        if (command != "generate" && command != "g")
        {
            System.Console.WriteLine("Unknown command. Use 'generate' or 'g'.");
            UsageManualMessage();
            return;
        }

        var filePath = args[1];

        if (string.IsNullOrWhiteSpace(filePath))
        {
            System.Console.WriteLine("File path is required.");
            UsageManualMessage();

            return;
        }

        if (!long.TryParse(args[2], out var fileSizeValue) || fileSizeValue <= 0)
        {
            System.Console.WriteLine("File size must be a positive integer.");
            UsageManualMessage();

            return;
        }

        if (!Enum.TryParse<FileSizeUnit>(args[3], true, out var unit))
        {
            System.Console.WriteLine($"Invalid size unit '{unit}'.");
            UsageManualMessage();

            return;
        }

        var fileSize = new FileSize(fileSizeValue, unit);

        var configuration = new LargeSortConfiguration
        {
            MaxAllowedFileSize = 10.Gb()
        };
        var logger = LoggerCreator.CreateConsole<TestFileGenerator>();
        var generator = new TestFileGenerator(configuration, logger: logger);

        try
        {
            generator.Generate(filePath, fileSize);
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"Error generating file: {ex.Message}");
        }
    }

    private static string FileSizeValidUnits { get; } = string.Join("|", Enum.GetNames(typeof(FileSizeUnit)));

    private static void UsageManualMessage() => System.Console.WriteLine($"Usage: generate|g <file path> <file size> <size unit ({FileSizeValidUnits})>");
}
