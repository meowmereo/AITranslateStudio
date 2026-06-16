namespace AITranslateStudio.Core.Glossary;

public sealed record GlossaryApplyMatch
{
    public string EntryId { get; init; } = string.Empty;

    public string RawText { get; init; } = string.Empty;

    public string TargetText { get; init; } = string.Empty;

    public string Token { get; init; } = string.Empty;

    public int StartIndex { get; init; }

    public int Length { get; init; }

    public int Priority { get; init; }

    public bool Replaced { get; init; }
}
