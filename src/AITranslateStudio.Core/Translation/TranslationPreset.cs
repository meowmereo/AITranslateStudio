using AITranslateStudio.Core.Translation;

namespace AITranslateStudio.Core.Translation;

public sealed record TranslationPreset
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Name { get; init; } = string.Empty;

    public Guid ProviderProfileId { get; init; }

    public Guid PromptProfileId { get; init; }

    public int SegmentTargetTokens { get; init; } = 2500;

    public int SegmentMaximumTokens { get; init; } = 3500;

    public bool SegmentIncludeOverlapContext { get; init; }

    public int SegmentOverlapTokenLimit { get; init; } = 200;

    public DictionarySettings DictionarySettings { get; init; } = new();

    public ReviewSettings ReviewSettings { get; init; } = new();
}
