namespace AITranslateStudio.Application.Chapters;

public sealed record DeleteChapterResult(
    string DeletedFilePath,
    string BackupFilePath,
    string? DeletedSegmentPlanPath);
