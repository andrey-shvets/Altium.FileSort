using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.FileSorting;
using Practice.FileSort.Logging;

namespace Practice.FileSort.Console;

internal class Program
{
    private static LargeSortConfiguration Configuration { get; }
        = new LargeSortConfiguration
        {
            MaxAllowedFileSize = 11.Gb()
        };

    private static async Task Main(string[] args)
    {
        args = new[]
        {
            "sort",
            "C:/TempSort/input.txt",
            "C:/TempSort/output.txt"
        };

        if (args.Length < 2)
        {
            UsageManualMessageFileGeneration();
            UsageManualMessageFileSorting();
            return;
        }

        var command = args[0].ToLower();

        if (command == "generate" || command == "g")
        {
            ProcessFileGeneration(args[1..]);
            return;
        }

        if (command == "sort" || command == "s")
        {
            await ProcessFileSorting(args[1..]);
            return;
        }

        System.Console.WriteLine("Unknown command. Use 'generate' or 'g' to generate file, 'sort' or 's' to sort file.");
        UsageManualMessageFileGeneration();
        UsageManualMessageFileSorting();
    }

    private static void ProcessFileGeneration(string[] parameters)
    {
        if (parameters.Length < 3)
        {
            UsageManualMessageFileGeneration();
            return;
        }

        var filePath = parameters[0];

        if (string.IsNullOrWhiteSpace(filePath))
        {
            System.Console.WriteLine("File path is required.");
            UsageManualMessageFileGeneration();

            return;
        }

        if (!long.TryParse(parameters[1], out var fileSizeValue) || fileSizeValue <= 0)
        {
            System.Console.WriteLine("File size must be a positive integer.");
            UsageManualMessageFileGeneration();

            return;
        }

        if (!Enum.TryParse<FileSizeUnit>(parameters[2], true, out var unit))
        {
            System.Console.WriteLine($"Invalid size unit '{unit}'.");
            UsageManualMessageFileGeneration();

            return;
        }

        var fileSize = new FileSize(fileSizeValue, unit);

        var logger = LoggerCreator.CreateConsole<TestFileGenerator>();
        var generator = new TestFileGenerator(Configuration, logger: logger);

        try
        {
            generator.Generate(filePath, fileSize);
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"Error generating file: {ex.Message}");
        }

        return;
    }

    private static async Task ProcessFileSorting(string[] parameters)
    {
        if (parameters.Length < 2)
        {
            UsageManualMessageFileSorting();
            return;
        }

        var inputFilePath = parameters[0];
        var outputFilePath = parameters[1];

        if (string.IsNullOrWhiteSpace(inputFilePath))
        {
            System.Console.WriteLine("Input file path is required.");
            UsageManualMessageFileSorting();
            return;
        }

        if (string.IsNullOrWhiteSpace(outputFilePath))
        {
            System.Console.WriteLine("Output file path is required.");
            UsageManualMessageFileSorting();
            return;
        }

        var logger = LoggerCreator.CreateConsole<FileSorter>();
        var sorter = new FileSorter(Configuration, logger: logger);

        try
        {
            await sorter.SortFile(inputFilePath, outputFilePath);
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"Error sorting file: {ex.Message}");
        }
    }

    private static string FileSizeValidUnits { get; } = string.Join("|", Enum.GetNames(typeof(FileSizeUnit)));

    private static void UsageManualMessageFileGeneration() => System.Console.WriteLine($"Usage: generate|g <file path> <file size> <size unit ({FileSizeValidUnits})>");

    private static void UsageManualMessageFileSorting() => System.Console.WriteLine("Usage: sort|s <input file path> <output file path>");
}
