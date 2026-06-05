namespace AITranslateStudio.Core.Dictionaries;

public sealed record DictionaryValidationResult
{
    public bool IsValid => MissingTokens.Count == 0
        && DuplicatedTokens.Count == 0
        && UnexpectedTokens.Count == 0
        && BrokenTokens.Count == 0;

    public IReadOnlyList<string> MissingTokens { get; init; } = [];

    public IReadOnlyList<string> DuplicatedTokens { get; init; } = [];

    public IReadOnlyList<string> UnexpectedTokens { get; init; } = [];

    public IReadOnlyList<string> BrokenTokens { get; init; } = [];
}
