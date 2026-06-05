using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Settings;

public sealed record AppSettings
{
    public string Language { get; init; } = "en-US";

    public string Theme { get; init; } = "Dark";

    public IReadOnlyList<RecentProjectInfo> RecentProjects { get; init; } = [];

    public IReadOnlyList<ProviderProfile> ProviderProfiles { get; init; } = [];
}
