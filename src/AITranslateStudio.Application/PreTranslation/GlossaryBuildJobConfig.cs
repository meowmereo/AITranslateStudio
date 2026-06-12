namespace AITranslateStudio.Application.PreTranslation;

public sealed record GlossaryBuildJobConfig
{
    public string ProjectId { get; init; } = string.Empty;

    public IReadOnlyList<string> ChapterSourceFilePaths { get; init; } = [];

    public int MinPhraseLength { get; init; } = 2;

    public int MaxPhraseLength { get; init; } = 8;

    public int MinOccurrences { get; init; } = 3;

    public int MaxCandidates { get; init; } = 300;

    public int BatchSize { get; init; } = 30;

    public int SampleContextsPerTerm { get; init; } = 2;

    public int MaxContextCharsPerSample { get; init; } = 120;

    public bool ExcludeExistingGlossaryEntries { get; init; } = true;

    public bool MergeNestedPhrases { get; init; } = true;

    public bool UseAiClassification { get; init; } = true;
}
