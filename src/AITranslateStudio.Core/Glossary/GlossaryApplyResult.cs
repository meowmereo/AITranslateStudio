namespace AITranslateStudio.Core.Glossary;

public sealed record GlossaryApplyResult
{
    public string OriginalText { get; init; } = string.Empty;

    public string AppliedText { get; init; } = string.Empty;

    public IReadOnlyList<GlossaryApplyMatch> Matches { get; init; } = [];

    public IReadOnlyList<GlossaryApplyMatch> SkippedOverlaps { get; init; } = [];

    public IReadOnlyDictionary<string, string> RestoreMap { get; init; } = new Dictionary<string, string>();
}
