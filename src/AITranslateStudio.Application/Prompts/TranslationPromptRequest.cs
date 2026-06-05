using AITranslateStudio.Core.Dictionaries;

namespace AITranslateStudio.Application.Prompts;

public sealed record TranslationPromptRequest
{
    public string ProtectedSourceText { get; init; } = string.Empty;

    public IReadOnlyList<DictionaryEntry> GlossaryEntries { get; init; } = [];

    public string StylePrompt { get; init; } = string.Empty;
}
