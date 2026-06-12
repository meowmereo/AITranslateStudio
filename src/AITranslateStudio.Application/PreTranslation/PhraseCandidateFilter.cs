using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.TextAnalysis;

namespace AITranslateStudio.Application.PreTranslation;

public sealed class PhraseCandidateFilter : IPhraseCandidateFilter
{
    private readonly IDictionaryService _dictionaryService;

    public PhraseCandidateFilter(IDictionaryService dictionaryService)
    {
        _dictionaryService = dictionaryService;
    }

    public async Task<IReadOnlyList<PhraseCandidate>> FilterAsync(ProjectWorkspace workspace, IReadOnlyList<PhraseCandidate> candidates, GlossaryBuildJobConfig config, CancellationToken cancellationToken = default)
    {
        var filtered = candidates
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate.SourceText))
            .Where(candidate => !IsNoisyCandidate(candidate.SourceText))
            .ToList();

        if (config.ExcludeExistingGlossaryEntries)
        {
            var existing = await _dictionaryService.LoadProjectEntriesAsync(workspace, cancellationToken).ConfigureAwait(false);
            var existingSources = existing.Select(entry => entry.Source).ToHashSet(StringComparer.Ordinal);
            filtered = filtered.Where(candidate => !existingSources.Contains(candidate.SourceText)).ToList();
        }

        if (config.MergeNestedPhrases)
        {
            filtered = MergeNestedPhrases(filtered);
        }

        return filtered
            .OrderByDescending(candidate => candidate.Score)
            .ThenByDescending(candidate => candidate.PhraseLength)
            .ThenBy(candidate => candidate.SourceText, StringComparer.Ordinal)
            .Take(Math.Max(1, config.MaxCandidates))
            .ToArray();
    }

    private static List<PhraseCandidate> MergeNestedPhrases(IReadOnlyList<PhraseCandidate> candidates)
    {
        return candidates
            .Where(candidate => !candidates.Any(other =>
                !ReferenceEquals(candidate, other)
                && other.SourceText.Length > candidate.SourceText.Length
                && other.SourceText.Contains(candidate.SourceText, StringComparison.Ordinal)
                && other.OccurrenceCount >= candidate.OccurrenceCount))
            .ToList();
    }

    private static bool IsNoisyCandidate(string sourceText)
    {
        return sourceText.Length == 0 || sourceText.Distinct().Count() == 1;
    }
}
