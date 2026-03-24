using Practice.FileSort.Abstractions;
using Practice.FileSort.FileGenerator;
using Practice.FileSort.Tests.Abstractions;

namespace Practice.FileSort.Tests.FileGenerator
{
    public class TestFileGeneratorBase
    {
        protected static string TestFolder { get; } = Path.Combine(SharedTestData.BaseTestFolder, "FileGeneratorTests");
        protected TestFileGenerationConfiguration Configuration { get; private set; } = new() { MaxAllowedFileSize = 1.Mb() };
        protected TestFileGenerator Generator { get; private set; } = null!;

        [Before(Test)]
        public async Task SetUp()
        {
            Generator = new TestFileGenerator(Configuration);

            await Task.CompletedTask;
        }

        /// <summary>
        /// Generates a unique file path for a test file based on the current test context.
        /// </summary>
        /// <remarks>The generated file name includes the current test name and a GUID to ensure
        /// uniqueness.</remarks>
        public string GenerateTestFilePath()
        {
            var fileName = $"{TestContext.Current!.Metadata.TestName}_{Guid.NewGuid()}.txt";

            return Path.Combine(TestFolder, fileName);
        }
    }
}
