using AITranslateStudio.Core.Segments;

namespace AITranslateStudio.Application.Segments;

public sealed record SegmentPlan
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string ChapterSourceFilePath { get; init; } = string.Empty;

    public string ChapterSourceHash { get; init; } = string.Empty;

    public SegmentSettings Settings { get; init; } = new();

    public IReadOnlyList<SegmentMetadata> Segments { get; init; } = [];

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
