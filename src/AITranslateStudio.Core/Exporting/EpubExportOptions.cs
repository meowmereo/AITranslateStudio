namespace AITranslateStudio.Core.Exporting;

public sealed record EpubExportOptions
{
    public string? TargetFilePath { get; init; }

    public bool IncludeCoverIfValid { get; init; } = true;
}
