namespace AITranslateStudio.Core.Glossary;

public sealed record CustomGlossaryEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public string RawText { get; init; } = string.Empty;

    public string TargetText { get; init; } = string.Empty;

    public string Tag { get; init; } = string.Empty;
}
