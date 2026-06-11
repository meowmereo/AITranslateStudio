namespace AITranslateStudio.Application.Chapters;

public sealed record AutoProcessChaptersResult(
    int OriginalFileCount,
    int FinalChapterCount,
    int MergedFilesSplit,
    int CreatedChapterFiles,
    int RenamedChapterFiles,
    IReadOnlyList<string> BackupPaths);
