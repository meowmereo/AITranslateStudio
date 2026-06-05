using AITranslateStudio.Core.Chapters;

namespace AITranslateStudio.Application.Chapters;

public sealed record SplitMergedChapterResult(
    string OriginalFilePath,
    IReadOnlyList<ChapterMetadata> CreatedChapters);
