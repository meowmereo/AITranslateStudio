namespace AITranslateStudio.Application.Translation;

public sealed record TranslationOutputValidationResult
{
    public bool IsValid => Issues.Count == 0;

    public string CleanedText { get; init; } = string.Empty;

    public IReadOnlyList<string> Issues { get; init; } = [];
}
