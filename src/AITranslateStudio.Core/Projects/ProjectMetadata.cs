namespace AITranslateStudio.Core.Projects;

public sealed record ProjectMetadata
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Title { get; init; } = string.Empty;

    public string Author { get; init; } = "Unknown";

    public string Translator { get; init; } = string.Empty;

    public string SourceLanguage { get; init; } = "zh-CN";

    public string TargetLanguage { get; init; } = "vi-VN";

    public string Description { get; init; } = string.Empty;

    public string CoverImage { get; init; } = "assets/cover.jpg";

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset LastModifiedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
