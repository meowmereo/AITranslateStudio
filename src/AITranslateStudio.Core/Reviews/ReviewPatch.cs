namespace AITranslateStudio.Core.Reviews;

public sealed record ReviewPatch
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public int ChapterNumber { get; init; }

    public int? SegmentIndex { get; init; }

    public string Find { get; init; } = string.Empty;

    public string Replace { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;

    public ReviewPatchStatus Status { get; init; } = ReviewPatchStatus.Pending;

    public bool IsDictionarySafe { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
