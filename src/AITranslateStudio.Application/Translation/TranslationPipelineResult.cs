using AITranslateStudio.Application.Prompts;

namespace AITranslateStudio.Application.Translation;

public sealed record TranslationPipelineResult
{
    public string TranslatedText { get; init; } = string.Empty;

    public string ProtectedSourceText { get; init; } = string.Empty;

    public TranslationPrompt Prompt { get; init; } = new();

    public int Attempts { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
