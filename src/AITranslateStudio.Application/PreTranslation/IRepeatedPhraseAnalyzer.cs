using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.TextAnalysis;

namespace AITranslateStudio.Application.PreTranslation;

public interface IRepeatedPhraseAnalyzer
{
    Task<IReadOnlyList<PhraseCandidate>> AnalyzeAsync(ProjectWorkspace workspace, GlossaryBuildJobConfig config, CancellationToken cancellationToken = default);
}
