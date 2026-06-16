using AITranslateStudio.Core.Providers;
using AITranslateStudio.Core.Prompts;

namespace AITranslateStudio.Core.Jobs;

public sealed record TranslationJob
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public TranslationJobType JobType { get; init; } = TranslationJobType.Translate;

    public TranslationJobStatus Status { get; init; } = TranslationJobStatus.Pending;

    public string ChapterSourceFilePath { get; init; } = string.Empty;

    public IReadOnlyList<string> ChapterSourceFilePaths { get; init; } = [];

    public int ChapterCount => ChapterSourceFilePaths.Count > 0
        ? ChapterSourceFilePaths.Count
        : string.IsNullOrWhiteSpace(ChapterSourceFilePath) ? 0 : 1;

    public ProviderProfile ProviderProfile { get; init; } = new();

    public PromptProfile PromptProfile { get; init; } = new();

    public JobExecutionOptions ExecutionOptions { get; init; } = new();

    public string? GlossarySnapshotPath { get; init; }

    public string? GlossarySnapshotId { get; init; }

    public string? GlossarySnapshotName { get; init; }

    public int GlossarySnapshotEntryCount { get; init; }

    public int SegmentTargetTokens { get; init; } = 2500;

    public int SegmentMaximumTokens { get; init; } = 3500;

    public bool SegmentIncludeOverlapContext { get; init; }

    public int SegmentOverlapTokenLimit { get; init; } = 200;

    public IReadOnlyList<TranslationJobItem> Items { get; init; } = [];

    public IReadOnlyDictionary<string, string> TranslatedChapterTitles { get; init; } = new Dictionary<string, string>();

    public int TotalSegments => Items.Count;

    public int CompletedSegments => Items.Count(item => item.Status == TranslationJobItemStatus.Completed);

    public int FailedSegments => Items.Count(item => item.Status == TranslationJobItemStatus.Failed);

    public int? CurrentSegmentIndex { get; init; }

    public string? LastErrorMessage { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
