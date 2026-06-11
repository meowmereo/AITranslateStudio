namespace AITranslateStudio.Core.Jobs;

public sealed record TranslationJobItem
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string ChapterSourceFilePath { get; init; } = string.Empty;

    public int SegmentIndex { get; init; }

    public string SourceText { get; init; } = string.Empty;

    public string? OutputPath { get; init; }

    public TranslationJobItemStatus Status { get; init; } = TranslationJobItemStatus.Pending;

    public int RetryCount { get; init; }

    public string? ErrorMessage { get; init; }
}
