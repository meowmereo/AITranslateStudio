using AITranslateStudio.Core.Providers;
using AITranslateStudio.Core.Jobs;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Translation;
using AITranslateStudio.Application.Segments;

namespace AITranslateStudio.Application.Settings;

public sealed record AppSettings
{
    public string Language { get; init; } = "en-US";

    public string Theme { get; init; } = "Dark";

    public string TranslationStylePrompt { get; init; } = "Use natural Vietnamese prose. Preserve names, protected tokens, paragraph breaks, and punctuation.";

    public bool JobDebugModeEnabled { get; init; }

    public IReadOnlyList<RecentProjectInfo> RecentProjects { get; init; } = [];

    public IReadOnlyList<ProviderProfile> ProviderProfiles { get; init; } = [];

    public IReadOnlyList<PromptProfile> PromptProfiles { get; init; } = [];

    public IReadOnlyList<TranslationPreset> TranslationPresets { get; init; } = [];

    public IReadOnlyList<JobProviderSettings> JobProviderSettings { get; init; } = [];
}

public sealed record JobProviderSettings
{
    public string Key { get; init; } = string.Empty;

    public Guid ProviderProfileId { get; init; }

    public string ProviderId { get; init; } = string.Empty;

    public string ModelId { get; init; } = string.Empty;

    public string ProviderSettingsHash { get; init; } = string.Empty;

    public SegmentSettings SegmentSettings { get; init; } = new();

    public JobExecutionOptions ExecutionOptions { get; init; } = new();

    public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
