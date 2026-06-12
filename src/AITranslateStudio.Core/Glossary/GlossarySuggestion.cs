namespace AITranslateStudio.Core.Glossary;

public sealed record GlossarySuggestion
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public string ProjectId { get; init; } = string.Empty;

    public string JobId { get; init; } = string.Empty;

    public string SourceText { get; init; } = string.Empty;

    public string TargetText { get; init; } = string.Empty;

    public GlossaryEntryType Type { get; init; } = GlossaryEntryType.Unknown;

    public GlossaryStrategy Strategy { get; init; } = GlossaryStrategy.ReviewOnly;

    public GlossarySuggestionStatus Status { get; init; } = GlossarySuggestionStatus.Candidate;

    public double Confidence { get; init; }

    public int OccurrenceCount { get; init; }

    public IReadOnlyList<string> SampleContexts { get; init; } = [];

    public string? Note { get; init; }

    public string? Tag { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
