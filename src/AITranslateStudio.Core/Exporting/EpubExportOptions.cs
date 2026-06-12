namespace AITranslateStudio.Core.Exporting;

public sealed record EpubExportOptions
{
    public string? TargetFilePath { get; init; }

    public TextExportScope Scope { get; init; } = TextExportScope.ApprovedOnly;

    public bool IncludeCoverIfValid { get; init; } = true;

    public string? CoverImagePath { get; init; }

    public string? BookTitle { get; init; }

    public string? Author { get; init; }

    public string? Translator { get; init; }

    public string? Language { get; init; }

    public string? Description { get; init; }

    public EpubChapterTitleMode ChapterTitleMode { get; init; } = EpubChapterTitleMode.ReviewTitle;

    public string? ChapterTitlePattern { get; init; }

    public bool RemoveFirstLineWhenUsedAsTitle { get; init; } = true;

    public bool IncludeEpub3Navigation { get; init; } = true;
}
