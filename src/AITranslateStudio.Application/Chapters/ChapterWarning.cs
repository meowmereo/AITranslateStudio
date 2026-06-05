namespace AITranslateStudio.Application.Chapters;

public sealed record ChapterWarning(
    ChapterWarningType Type,
    string Message);
