namespace AITranslateStudio.Core.Dictionaries;

public sealed record DictionaryMatch
{
    public DictionaryEntry Entry { get; init; } = new();

    public int StartIndex { get; init; }

    public int Length { get; init; }

    public string? Token { get; init; }

    public string Replacement { get; init; } = string.Empty;
}
