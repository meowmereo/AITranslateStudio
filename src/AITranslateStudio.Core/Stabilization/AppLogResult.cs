namespace AITranslateStudio.Core.Stabilization;

public sealed record AppLogResult
{
    public string DisplayName { get; init; } = string.Empty;

    public string Path { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;
}
