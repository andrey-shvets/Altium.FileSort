using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Running;

var config = DefaultConfig.Instance
    .AddLogger(ConsoleLogger.Default)
    .AddLogger(new StreamLogger(File.CreateText($"benchmark_sorting_{DateTime.UtcNow:yyyyMMdd_HHmmss}.log")))
    .WithSummaryStyle(
    SummaryStyle.Default
        .WithMaxParameterColumnWidth(80))
    .AddJob(Job.Default
        .WithWarmupCount(3)
        .WithMinIterationCount(5)
        .WithMaxIterationCount(30));

BenchmarkSwitcher
            .FromAssembly(typeof(Program).Assembly)
            .Run(args, config);
