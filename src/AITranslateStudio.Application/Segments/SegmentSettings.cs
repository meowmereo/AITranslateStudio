namespace AITranslateStudio.Application.Segments;

public sealed record SegmentSettings
{
    public int TargetTokens { get; init; } = 2500;

    public int MaximumTokens { get; init; } = 3500;

    public bool IncludeOverlapContext { get; init; }

    public int OverlapTokenLimit { get; init; } = 200;
}
