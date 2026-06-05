namespace AITranslateStudio.Core.Reviews;

public sealed record ReviewVersion
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public int ChapterNumber { get; init; }

    public ReviewVersionType VersionType { get; init; }

    public string FilePath { get; init; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
