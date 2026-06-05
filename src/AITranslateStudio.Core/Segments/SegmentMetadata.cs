namespace AITranslateStudio.Core.Segments;

public sealed record SegmentMetadata
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public int SegmentIndex { get; init; }

    public int TokenCount { get; init; }

    public int CharacterCount { get; init; }

    public int StartPosition { get; init; }

    public int EndPosition { get; init; }

    public string SourceTextHash { get; init; } = string.Empty;

    public string PreviewText { get; init; } = string.Empty;

    public string SourceText { get; init; } = string.Empty;

    public string? PreviousContext { get; init; }

    public SegmentStatus Status { get; init; } = SegmentStatus.Pending;
}
