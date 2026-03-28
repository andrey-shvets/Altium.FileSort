using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Running;

var config = DefaultConfig.Instance
    .AddLogger(ConsoleLogger.Default)
    .AddLogger(new StreamLogger(File.CreateText($"benchmark_generation_{DateTime.UtcNow:yyyyMMdd_HHmmss}.log")))
    .WithSummaryStyle(
    SummaryStyle.Default
        .WithMaxParameterColumnWidth(80));

BenchmarkSwitcher
            .FromAssembly(typeof(Program).Assembly)
            .Run(args, config);
