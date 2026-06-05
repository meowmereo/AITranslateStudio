using AITranslateStudio.Core.Chapters;

namespace AITranslateStudio.Application.Chapters;

public sealed record ChapterCatalog(
    IReadOnlyList<ChapterMetadata> Chapters,
    IReadOnlyList<ChapterWarning> Warnings);
