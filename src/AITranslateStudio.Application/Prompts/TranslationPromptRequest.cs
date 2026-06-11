using AITranslateStudio.Core.Dictionaries;

namespace AITranslateStudio.Application.Prompts;

public sealed record TranslationPromptRequest
{
    public string ProtectedSourceText { get; init; } = string.Empty;

    public IReadOnlyList<DictionaryEntry> GlossaryEntries { get; init; } = [];

    public string StylePrompt { get; init; } = string.Empty;

    public string SourceLanguage { get; init; } = string.Empty;

    public string TargetLanguage { get; init; } = string.Empty;

    public string Genre { get; init; } = string.Empty;

    public string TerminologyRules { get; init; } = string.Empty;

    public string OutputRules { get; init; } = string.Empty;
}
