namespace AITranslateStudio.Core.Reviews;

public sealed record ReviewChapter
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public int ChapterNumber { get; init; }

    public string Title { get; init; } = string.Empty;

    public string SourceFilePath { get; init; } = string.Empty;

    public string DraftPath { get; init; } = string.Empty;

    public string? FinalPath { get; init; }

    public ReviewChapterStatus Status { get; init; } = ReviewChapterStatus.Translated;

    public int WordCount { get; init; }

    public bool IsApprovedLocked { get; init; }

    public string ReviewNote { get; init; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
