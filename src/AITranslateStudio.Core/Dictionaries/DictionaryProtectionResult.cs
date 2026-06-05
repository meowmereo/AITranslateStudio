namespace AITranslateStudio.Core.Dictionaries;

public sealed record DictionaryProtectionResult
{
    public string OriginalText { get; init; } = string.Empty;

    public string ProtectedText { get; init; } = string.Empty;

    public IReadOnlyList<DictionaryMatch> Matches { get; init; } = [];

    public IReadOnlyList<DictionaryEntry> Hints { get; init; } = [];

    public IReadOnlyDictionary<string, string> TokenMap { get; init; } = new Dictionary<string, string>();
}
