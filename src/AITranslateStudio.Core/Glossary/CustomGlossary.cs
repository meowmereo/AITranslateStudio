namespace AITranslateStudio.Core.Glossary;

public sealed record CustomGlossary
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public string ProjectId { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public IReadOnlyList<CustomGlossaryEntry> Entries { get; init; } = [];

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
