namespace AITranslateStudio.Core.Glossary;

public sealed record GlossaryApplyReport
{
    public Guid JobId { get; init; }

    public Guid JobItemId { get; init; }

    public string ChapterSourceFilePath { get; init; } = string.Empty;

    public int SegmentIndex { get; init; }

    public string? GlossaryId { get; init; }

    public string? GlossaryName { get; init; }

    public int AppliedCount { get; init; }

    public int SkippedOverlapCount { get; init; }

    public IReadOnlyList<string> MissingTargetTexts { get; init; } = [];

    public IReadOnlyList<string> UnrestoredTokens { get; init; } = [];

    public IReadOnlyList<GlossaryApplyMatch> Matches { get; init; } = [];

    public IReadOnlyList<GlossaryApplyMatch> SkippedOverlaps { get; init; } = [];

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
