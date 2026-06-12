namespace AITranslateStudio.Core.Glossary;

public sealed record ProjectGlossaryEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public string ProjectId { get; init; } = string.Empty;

    public string SourceText { get; init; } = string.Empty;

    public string TargetText { get; init; } = string.Empty;

    public GlossaryEntryType Type { get; init; } = GlossaryEntryType.Unknown;

    public GlossaryStrategy Strategy { get; init; } = GlossaryStrategy.ReviewOnly;

    public bool Enabled { get; init; } = true;

    public bool CaseSensitive { get; init; } = true;

    public int Priority { get; init; }

    public int OccurrenceCount { get; init; }

    public string? Note { get; init; }

    public string? CreatedFromSuggestionId { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
