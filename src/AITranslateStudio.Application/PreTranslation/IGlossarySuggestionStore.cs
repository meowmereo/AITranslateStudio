using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Glossary;

namespace AITranslateStudio.Application.PreTranslation;

public interface IGlossarySuggestionStore
{
    Task<IReadOnlyList<GlossarySuggestion>> LoadAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);

    Task SaveAsync(ProjectWorkspace workspace, IReadOnlyList<GlossarySuggestion> suggestions, CancellationToken cancellationToken = default);

    Task ClearAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);
}
