namespace AITranslateStudio.Core.TextAnalysis;

public sealed record PhraseCandidate
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public string ProjectId { get; init; } = string.Empty;

    public string SourceText { get; init; } = string.Empty;

    public int OccurrenceCount { get; init; }

    public int PhraseLength { get; init; }

    public double Score { get; init; }

    public IReadOnlyList<string> SampleContexts { get; init; } = [];

    public string Status { get; init; } = "Candidate";

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
