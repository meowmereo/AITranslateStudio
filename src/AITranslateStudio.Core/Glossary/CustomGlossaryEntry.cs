namespace AITranslateStudio.Core.Glossary;

public sealed record CustomGlossaryEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public string RawText { get; init; } = string.Empty;

    public string TargetText { get; init; } = string.Empty;

    public string Tag { get; init; } = string.Empty;

    public GlossaryEntryType Type { get; init; } = GlossaryEntryType.Unknown;

    public GlossaryStrategy Strategy { get; init; } = GlossaryStrategy.ReplaceBeforeTranslate;

    public bool Enabled { get; init; } = true;

    public int Priority { get; init; }

    public int OccurrenceCount { get; init; }

    public string? Note { get; init; }

    public string? CreatedFromSuggestionId { get; init; }

    public IReadOnlyList<string> SampleContexts { get; init; } = [];
}
