using AITranslateStudio.Core.Providers;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Translation;

namespace AITranslateStudio.Application.Settings;

public sealed record AppSettings
{
    public string Language { get; init; } = "en-US";

    public string Theme { get; init; } = "Dark";

    public string TranslationStylePrompt { get; init; } = "Use natural Vietnamese prose. Preserve names, protected tokens, paragraph breaks, and punctuation.";

    public IReadOnlyList<RecentProjectInfo> RecentProjects { get; init; } = [];

    public IReadOnlyList<ProviderProfile> ProviderProfiles { get; init; } = [];

    public IReadOnlyList<PromptProfile> PromptProfiles { get; init; } = [];

    public IReadOnlyList<TranslationPreset> TranslationPresets { get; init; } = [];
}
