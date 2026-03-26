namespace Practice.FileGenerator.Benchmarks;

public record StrategySetup<T>(string Name, T Strategy)
{
    public StrategySetup(T strategy) : this(strategy?.GetType().Name ?? "", strategy) { }
    public override string ToString() => Name;
}
