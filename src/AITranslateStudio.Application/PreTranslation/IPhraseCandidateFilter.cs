using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.TextAnalysis;

namespace AITranslateStudio.Application.PreTranslation;

public interface IPhraseCandidateFilter
{
    Task<IReadOnlyList<PhraseCandidate>> FilterAsync(ProjectWorkspace workspace, IReadOnlyList<PhraseCandidate> candidates, GlossaryBuildJobConfig config, CancellationToken cancellationToken = default);
}
