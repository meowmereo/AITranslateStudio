using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Glossary;

namespace AITranslateStudio.Application.PreTranslation;

public interface ICustomGlossaryStore
{
    Task<IReadOnlyList<CustomGlossary>> LoadAllAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);

    Task<CustomGlossary?> LoadAsync(ProjectWorkspace workspace, string glossaryId, CancellationToken cancellationToken = default);

    Task<CustomGlossary> SaveAsync(ProjectWorkspace workspace, CustomGlossary glossary, CancellationToken cancellationToken = default);

    Task DeleteAsync(ProjectWorkspace workspace, string glossaryId, CancellationToken cancellationToken = default);
}
