namespace AITranslateStudio.Core.Exporting;

public sealed record TextExportResult
{
    public int ChapterCount { get; init; }

    public IReadOnlyList<string> ExportedFiles { get; init; } = [];

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
