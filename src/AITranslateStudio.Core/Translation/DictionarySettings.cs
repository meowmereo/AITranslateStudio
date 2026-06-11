namespace AITranslateStudio.Core.Translation;

public sealed record DictionarySettings
{
    public bool UseProjectDictionary { get; init; } = true;

    public bool UseContextHints { get; init; } = true;
}
