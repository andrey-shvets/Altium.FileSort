using Practice.FileSort.Abstractions;
using static Practice.FileSort.Tests.Tools.TestTools;

namespace Practice.FileSort.Tests.FileGenerator
{
    public abstract class TestFileGeneratorBase
    {
        protected static string TestBaseFolder { get; } = Path.Combine(SharedTestData.BaseTestFolder, "FileGeneratorTests");
        protected LargeSortConfiguration Configuration { get; private set; } = new() { MaxAllowedFileSize = 1.Mb() };

        /// <summary>
        /// Generates a unique file path for a test file based on the current test context.
        /// </summary>
        /// <remarks>The generated file name includes the current test name and a GUID to ensure
        /// uniqueness.</remarks>
        public string GenerateTestFilePath()
        {
            var fileName = $"{TestContext.Current!.Metadata.TestName}_{GenerateUniqueString()}.txt";

            return Path.Combine(TestBaseFolder, fileName);
        }
    }
}
