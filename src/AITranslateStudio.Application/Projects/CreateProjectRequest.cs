namespace AITranslateStudio.Application.Projects;

public sealed record CreateProjectRequest
{
    public required string ParentDirectory { get; init; }

    public required string Title { get; init; }

    public string Author { get; init; } = "Unknown";

    public string Translator { get; init; } = string.Empty;

    public string SourceLanguage { get; init; } = "zh-CN";

    public string TargetLanguage { get; init; } = "vi-VN";

    public string Description { get; init; } = string.Empty;
}
