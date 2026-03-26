namespace Practice.FileSort.Tests.Tools
{
    public static class TestTools
    {
        public static string GenerateUniqueString() => $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Random.Shared.Next(1000, 9999)}";
    }
}
