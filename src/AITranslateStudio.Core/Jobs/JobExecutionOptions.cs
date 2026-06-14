namespace AITranslateStudio.Core.Jobs;

public sealed record JobExecutionOptions
{
    public int TimeoutSeconds { get; init; } = 120;

    public int RetryCount { get; init; } = 3;

    public string SpeedMode { get; init; } = "Safe sequential";

    public bool EnableApiRateLimit { get; init; }

    public int RequestsPerMinute { get; init; }

    public int TokensPerMinute { get; init; }

    public int RequestsPerDay { get; init; }

    public bool EnablePreTranslationGlossary { get; init; }

    public string? PreTranslationGlossaryId { get; init; }

    public string? PreTranslationGlossaryName { get; init; }

    public bool UseSelectedPreTranslationGlossaryEntriesOnly { get; init; }

    public IReadOnlyList<string> SelectedPreTranslationGlossaryEntryIds { get; init; } = [];

    public bool ReplaceGlossaryRawWithTags { get; init; } = true;

    public bool RestoreGlossaryTagsAfterTranslation { get; init; } = true;

    public bool EnableTranslatedChapterTitle { get; init; }

    public string ChapterTitlePrompt { get; init; } = string.Empty;
}
