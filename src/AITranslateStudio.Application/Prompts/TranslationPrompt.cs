namespace AITranslateStudio.Application.Prompts;

public sealed record TranslationPrompt
{
    public string CorePrompt { get; init; } = string.Empty;

    public string StylePrompt { get; init; } = string.Empty;

    public string DynamicGlossary { get; init; } = string.Empty;

    public string SourceText { get; init; } = string.Empty;

    public string InstructionPrompt { get; init; } = string.Empty;

    public string FullPrompt { get; init; } = string.Empty;
}
