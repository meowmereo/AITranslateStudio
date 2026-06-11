namespace AITranslateStudio.Core.Prompts;

public sealed record PromptProfile
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Name { get; init; } = string.Empty;

    public string SourceLanguage { get; init; } = "zh-CN";

    public string TargetLanguage { get; init; } = "vi-VN";

    public string Genre { get; init; } = string.Empty;

    public string StylePrompt { get; init; } = string.Empty;

    public string CorePromptId { get; init; } = "app.default.translate";

    public string ReviewPrompt { get; init; } = string.Empty;

    public string PolishPrompt { get; init; } = string.Empty;

    public string TerminologyRules { get; init; } = string.Empty;

    public string OutputRules { get; init; } = string.Empty;

    public bool UseProjectDictionary { get; init; } = true;

    public bool UseContextHints { get; init; } = true;

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
