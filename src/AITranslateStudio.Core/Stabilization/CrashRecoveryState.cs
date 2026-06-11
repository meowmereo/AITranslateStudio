namespace AITranslateStudio.Core.Stabilization;

public sealed record CrashRecoveryState
{
    public bool PreviousSessionCrashed { get; init; }

    public DateTimeOffset? PreviousStartTimeUtc { get; init; }
}
