namespace AITranslateStudio.Core.Exporting;

public sealed record TextExportOptions
{
    public TextExportScope Scope { get; init; } = TextExportScope.ApprovedOnly;

    public bool ExportPerChapterFiles { get; init; } = true;

    public bool ExportMergedNovel { get; init; } = true;

    public string? TargetDirectory { get; init; }
}
