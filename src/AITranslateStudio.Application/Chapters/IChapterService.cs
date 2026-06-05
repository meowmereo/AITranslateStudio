using AITranslateStudio.Application.Projects;

namespace AITranslateStudio.Application.Chapters;

public interface IChapterService
{
    Task<ChapterCatalog> LoadCatalogAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);
}
