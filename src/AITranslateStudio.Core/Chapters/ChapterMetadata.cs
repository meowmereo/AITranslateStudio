namespace AITranslateStudio.Core.Chapters;

public sealed record ChapterMetadata
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public int ChapterNumber { get; init; }

    public string Title { get; init; } = string.Empty;

    public string SourceFilePath { get; init; } = string.Empty;

    public int CharacterCount { get; init; }

    public ChapterStatus Status { get; init; } = ChapterStatus.PendingTranslation;

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
