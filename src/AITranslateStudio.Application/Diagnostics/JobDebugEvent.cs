namespace AITranslateStudio.Application.Diagnostics;

public sealed record JobDebugEvent
{
    public DateTimeOffset TimestampUtc { get; init; } = DateTimeOffset.UtcNow;

    public Guid? JobId { get; init; }

    public string Category { get; init; } = "job";

    public string Message { get; init; } = string.Empty;

    public string? Detail { get; init; }
}
