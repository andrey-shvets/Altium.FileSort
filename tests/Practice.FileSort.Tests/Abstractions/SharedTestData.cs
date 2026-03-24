using System.Text.RegularExpressions;

namespace Practice.FileSort.Tests.Abstractions;

public static class SharedTestData
{
    public const int MaxLineLength = 128;
    public static string BaseTestFolder { get; set; } = string.Empty;
    public static Regex LineFormatRegex { get; } = new(@$"^(\d+)\. (.{{1,{MaxLineLength}}})$", RegexOptions.Compiled);
}
