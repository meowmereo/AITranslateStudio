namespace AITranslateStudio.Application.Providers;

public sealed record TranslationProviderResponse
{
    public string TranslatedText { get; init; } = string.Empty;

    public int InputTokens { get; init; }

    public int OutputTokens { get; init; }

    public TimeSpan Duration { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
