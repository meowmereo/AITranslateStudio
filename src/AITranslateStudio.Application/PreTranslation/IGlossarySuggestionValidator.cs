using AITranslateStudio.Core.Glossary;
using AITranslateStudio.Core.TextAnalysis;

namespace AITranslateStudio.Application.PreTranslation;

public interface IGlossarySuggestionValidator
{
    IReadOnlyList<GlossarySuggestion> ValidateJson(string projectId, string jobId, IReadOnlyList<PhraseCandidate> candidates, string json);
}
