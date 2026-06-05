namespace AITranslateStudio.Application.Importing;

public sealed record ImportResult(
    IReadOnlyList<ImportedChapterInfo> ImportedChapters,
    IReadOnlyList<SkippedImportItem> SkippedItems)
{
    public int ImportedCount => ImportedChapters.Count;

    public int SkippedCount => SkippedItems.Count;
}
