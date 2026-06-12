using AITranslateStudio.Application.Projects;

namespace AITranslateStudio.Application.Chapters;

public interface IChapterService
{
    Task<ChapterCatalog> LoadCatalogAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);

    Task<AutoProcessChaptersResult> AutoProcessChaptersAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);

    Task<SplitMergedChapterResult> SplitMergedChapterAsync(ProjectWorkspace workspace, string sourceFilePath, CancellationToken cancellationToken = default);

    Task<SplitMergedChapterResult> SplitMergedChapterByPatternAsync(ProjectWorkspace workspace, string sourceFilePath, string headingPattern, CancellationToken cancellationToken = default);

    Task RenameChapterAsync(ProjectWorkspace workspace, string sourceFilePath, string title, CancellationToken cancellationToken = default);

    Task ReorderChapterAsync(ProjectWorkspace workspace, string sourceFilePath, int chapterNumber, CancellationToken cancellationToken = default);

    Task<DeleteChapterResult> DeleteChapterAsync(ProjectWorkspace workspace, string sourceFilePath, CancellationToken cancellationToken = default);
}
