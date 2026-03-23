namespace Practice.FileSort.FileGenerator;

public record TestFileGenerationConfiguration
{
    public FileSize MaxAllowedFileSize { get; set; } = FileSize.FromMegabytes(5);
}
