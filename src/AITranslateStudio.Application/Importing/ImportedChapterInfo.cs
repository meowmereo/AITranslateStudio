namespace AITranslateStudio.Application.Importing;

public sealed record ImportedChapterInfo(
    int ChapterNumber,
    string SourceFilePath,
    string OriginalSourcePath,
    string DisplayName,
    int CharacterCount);
