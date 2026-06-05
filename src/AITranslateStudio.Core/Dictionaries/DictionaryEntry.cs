namespace AITranslateStudio.Core.Dictionaries;

public sealed record DictionaryEntry
{
    public string Source { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public DictionaryEntryType Type { get; init; } = DictionaryEntryType.GeneralTerm;

    public DictionaryLockMode LockMode { get; init; } = DictionaryLockMode.Token;

    public int Priority { get; init; } = 0;

    public bool IsEnabled { get; init; } = true;

    public string Note { get; init; } = string.Empty;

    public DictionaryScope Scope { get; init; } = DictionaryScope.Project;
}
