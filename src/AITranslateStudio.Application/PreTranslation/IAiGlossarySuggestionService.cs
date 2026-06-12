using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Glossary;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Core.TextAnalysis;

namespace AITranslateStudio.Application.PreTranslation;

public interface IAiGlossarySuggestionService
{
    Task<IReadOnlyList<GlossarySuggestion>> SuggestAsync(ProjectWorkspace workspace, GlossaryBuildJobConfig config, IReadOnlyList<PhraseCandidate> candidates, ProviderProfile providerProfile, CancellationToken cancellationToken = default);
}
