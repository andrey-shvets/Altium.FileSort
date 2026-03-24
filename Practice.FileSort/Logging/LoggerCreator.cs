using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Practice.FileSort.Logging;

public static class LoggerCreator
{
    public static ILogger<T> CreateConsole<T>()
    {
        var factory = LoggerFactory.Create(b => b.AddConsole());
        return factory.CreateLogger<T>();
    }

    public static ILogger<T> CreateNone<T>()
    {
        return NullLogger<T>.Instance;
    }
}
