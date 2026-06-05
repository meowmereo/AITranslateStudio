namespace AITranslateStudio.Application.Settings;

public sealed record AppSettings
{
    public string Language { get; init; } = "en-US";

    public string Theme { get; init; } = "Dark";

    public IReadOnlyList<RecentProjectInfo> RecentProjects { get; init; } = [];
}
