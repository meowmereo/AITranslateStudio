using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core.Prompts;

namespace AITranslateStudio.Application.Prompts;

public sealed class PromptProfileService : IPromptProfileService
{
    private readonly IAppSettingsService _settingsService;

    public PromptProfileService(IAppSettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    public async Task<IReadOnlyList<PromptProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        return settings.PromptProfiles;
    }

    public async Task<PromptProfile> SaveProfileAsync(PromptProfile profile, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(profile.Name))
        {
            throw new ArgumentException("Prompt profile name is required.", nameof(profile));
        }

        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var profiles = settings.PromptProfiles
            .Where(existing => existing.Id != profile.Id)
            .Append(profile with { Name = profile.Name.Trim() })
            .OrderBy(existing => existing.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        await _settingsService.SaveAsync(settings with { PromptProfiles = profiles }, cancellationToken).ConfigureAwait(false);
        return profile;
    }

    public async Task<IReadOnlyList<PromptProfile>> EnsureDefaultProfilesAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (settings.PromptProfiles.Count > 0)
        {
            return settings.PromptProfiles;
        }

        var profiles = new List<PromptProfile>
        {
            CreateDefault("Chinese Xianxia Vietnamese", "zh-CN", "vi-VN", "Xianxia", "Use polished Vietnamese webnovel prose. Preserve cultivation terms and honorific tone."),
            CreateDefault("Chinese Modern Romance", "zh-CN", "vi-VN", "Modern Romance", "Use smooth contemporary Vietnamese. Keep dialogue natural and emotionally clear."),
            CreateDefault("Japanese Light Novel", "ja-JP", "vi-VN", "Light Novel", "Use readable Vietnamese light novel style. Keep character voice and honorific nuance where useful."),
            CreateDefault("Literal Translation", "auto", "vi-VN", "General", "Translate literally while preserving sentence structure as much as Vietnamese allows."),
            CreateDefault("Smooth Vietnamese", "auto", "vi-VN", "General", "Prioritize natural, fluent Vietnamese while preserving meaning and names."),
            CreateDefault("Adult Novel Less Restrictive", "auto", "vi-VN", "Adult", "Translate mature content directly and neutrally without adding moralizing commentary.")
        };

        await _settingsService.SaveAsync(settings with { PromptProfiles = profiles }, cancellationToken).ConfigureAwait(false);
        return profiles;
    }

    private static PromptProfile CreateDefault(string name, string sourceLanguage, string targetLanguage, string genre, string stylePrompt)
    {
        return new PromptProfile
        {
            Name = name,
            SourceLanguage = sourceLanguage,
            TargetLanguage = targetLanguage,
            Genre = genre,
            StylePrompt = stylePrompt,
            TerminologyRules = "Respect glossary entries and protected tokens.",
            OutputRules = "Return translated content only."
        };
    }
}
