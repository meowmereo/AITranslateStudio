namespace AITranslateStudio.Core.Stabilization;

public sealed record ProjectSnapshotResult
{
    public string SnapshotPath { get; init; } = string.Empty;

    public int FileCount { get; init; }

    public long ByteCount { get; init; }
}
