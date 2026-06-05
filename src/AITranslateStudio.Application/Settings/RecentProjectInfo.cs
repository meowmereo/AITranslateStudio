namespace AITranslateStudio.Application.Settings;

public sealed record RecentProjectInfo
{
    public string Title { get; init; } = string.Empty;

    public string Path { get; init; } = string.Empty;

    public DateTimeOffset LastOpenedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
