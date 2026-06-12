using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Glossary;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Core.TextAnalysis;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AITranslateStudio.Application.PreTranslation;

public sealed class AiGlossarySuggestionService : IAiGlossarySuggestionService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private const string PromptTemplate = """
You are a glossary extraction assistant for Chinese-to-Vietnamese novel translation.

Classify and translate the following repeated terms.

Return valid JSON only.
Do not include explanations outside JSON.

Allowed types:
CharacterName, Location, Organization, SkillOrTechnique, ItemOrArtifact,
CultivationTerm, TitleOrHonorific, SpeciesOrRace, RealmOrLevel,
CommonPhrase, PronounOrAddressing, Unknown, Ignore

Allowed strategies:
ProtectThenReplace, ReplaceBeforeTranslate, PromptOnly, TranslateOnly, Ignore, ReviewOnly

Strategy rules:
- CharacterName: usually ProtectThenReplace
- Location: ProtectThenReplace or TranslateOnly
- Organization: usually ProtectThenReplace
- CultivationTerm: PromptOnly or ReplaceBeforeTranslate
- SkillOrTechnique: TranslateOnly
- ItemOrArtifact: TranslateOnly
- CommonPhrase: PromptOnly or Ignore
- Unknown: ReviewOnly
- Ignore: Ignore

Return JSON array:
[
  {
    "source": "...",
    "type": "CharacterName",
    "target": "...",
    "strategy": "ProtectThenReplace",
    "confidence": 0.95,
    "note": "short note"
  }
]
""";

    private readonly IProviderResolver _providerResolver;
    private readonly IProviderKeySelector _keySelector;
    private readonly IProviderProfileService _providerProfileService;
    private readonly IGlossarySuggestionValidator _validator;

    public AiGlossarySuggestionService(
        IProviderResolver providerResolver,
        IProviderKeySelector keySelector,
        IProviderProfileService providerProfileService,
        IGlossarySuggestionValidator validator)
    {
        _providerResolver = providerResolver;
        _keySelector = keySelector;
        _providerProfileService = providerProfileService;
        _validator = validator;
    }

    public async Task<IReadOnlyList<GlossarySuggestion>> SuggestAsync(ProjectWorkspace workspace, GlossaryBuildJobConfig config, IReadOnlyList<PhraseCandidate> candidates, ProviderProfile providerProfile, CancellationToken cancellationToken = default)
    {
        if (candidates.Count == 0)
        {
            return [];
        }

        if (string.Equals(providerProfile.ProviderId, "mock.ai", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Select a real provider profile before running AI Glossary Builder.");
        }

        var provider = _providerResolver.Resolve(providerProfile);
        var activeProfile = providerProfile;
        var suggestions = new List<GlossarySuggestion>();
        var jobId = Guid.NewGuid().ToString("N");
        var projectId = string.IsNullOrWhiteSpace(config.ProjectId) ? workspace.Metadata.Id.ToString("N") : config.ProjectId;
        var keyRequired = ProviderProfileRuntimeOptions.IsApiKeyRequired(activeProfile);

        if (!config.UseAiClassification)
        {
            return await TranslateOnlyAsync(config, candidates, provider, activeProfile, jobId, projectId, cancellationToken).ConfigureAwait(false);
        }

        foreach (var batch in candidates.Chunk(Math.Max(1, config.BatchSize)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var key = _keySelector.SelectKey(activeProfile);
            if (keyRequired && key is null)
            {
                throw new InvalidOperationException($"No enabled provider key is available for profile '{activeProfile.Name}'.");
            }

            try
            {
                var response = await provider.TranslateAsync(new TranslationProviderRequest
                {
                    SourceText = JsonSerializer.Serialize(batch.Select(ToAiInput), JsonOptions),
                    Prompt = PromptTemplate,
                    Profile = activeProfile,
                    KeyReference = key,
                    Temperature = 0,
                    MaxOutputTokens = activeProfile.MaxOutputTokens,
                    Metadata = new Dictionary<string, string>
                    {
                        ["pipeline"] = "glossary-build",
                        ["candidateCount"] = batch.Length.ToString()
                    }
                }, cancellationToken).ConfigureAwait(false);

                if (key is not null)
                {
                    activeProfile = await _providerProfileService.MarkKeyUsedAsync(activeProfile.Id, key.Id, DateTimeOffset.UtcNow, cancellationToken).ConfigureAwait(false);
                }
                suggestions.AddRange(_validator.ValidateJson(projectId, jobId, batch, response.TranslatedText));
            }
            catch (ProviderRequestException ex) when (ex.ShouldTryNextKey && key is not null)
            {
                activeProfile = await _providerProfileService
                    .MarkKeyFailedAsync(activeProfile.Id, key.Id, ex.Message, DateTimeOffset.UtcNow.AddMinutes(10), cancellationToken)
                    .ConfigureAwait(false);
                suggestions.AddRange(batch.Select(candidate => CreateErrorSuggestion(projectId, jobId, candidate, ex.Message)));
            }
        }

        return suggestions;
    }

    private async Task<IReadOnlyList<GlossarySuggestion>> TranslateOnlyAsync(
        GlossaryBuildJobConfig config,
        IReadOnlyList<PhraseCandidate> candidates,
        ITranslationProvider provider,
        ProviderProfile providerProfile,
        string jobId,
        string projectId,
        CancellationToken cancellationToken)
    {
        var activeProfile = providerProfile;
        var suggestions = new List<GlossarySuggestion>();
        var keyRequired = ProviderProfileRuntimeOptions.IsApiKeyRequired(activeProfile);

        foreach (var candidate in candidates.Take(Math.Max(1, config.MaxCandidates)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var key = _keySelector.SelectKey(activeProfile);
            if (keyRequired && key is null)
            {
                throw new InvalidOperationException($"No enabled provider key is available for profile '{activeProfile.Name}'.");
            }

            try
            {
                var response = await provider.TranslateAsync(new TranslationProviderRequest
                {
                    SourceText = candidate.SourceText,
                    Prompt = "Translate this glossary term only. Return only the translated term.",
                    Profile = activeProfile,
                    KeyReference = key,
                    Temperature = 0,
                    MaxOutputTokens = activeProfile.MaxOutputTokens,
                    Metadata = new Dictionary<string, string>
                    {
                        ["pipeline"] = "glossary-translate-only",
                        ["sourceLanguage"] = "zh-CN",
                        ["targetLanguage"] = "vi-VN"
                    }
                }, cancellationToken).ConfigureAwait(false);

                if (key is not null)
                {
                    activeProfile = await _providerProfileService.MarkKeyUsedAsync(activeProfile.Id, key.Id, DateTimeOffset.UtcNow, cancellationToken).ConfigureAwait(false);
                }
                suggestions.Add(new GlossarySuggestion
                {
                    ProjectId = projectId,
                    JobId = jobId,
                    SourceText = candidate.SourceText,
                    TargetText = response.TranslatedText.Trim(),
                    Type = GlossaryEntryType.Unknown,
                    Strategy = GlossaryStrategy.TranslateOnly,
                    Status = GlossarySuggestionStatus.Suggested,
                    Confidence = 0.5,
                    OccurrenceCount = candidate.OccurrenceCount,
                    SampleContexts = candidate.SampleContexts,
                    Note = "Translated only. Classify manually or run AI classification."
                });
            }
            catch (ProviderRequestException ex) when (ex.ShouldTryNextKey && key is not null)
            {
                activeProfile = await _providerProfileService
                    .MarkKeyFailedAsync(activeProfile.Id, key.Id, ex.Message, DateTimeOffset.UtcNow.AddMinutes(10), cancellationToken)
                    .ConfigureAwait(false);
                suggestions.Add(CreateErrorSuggestion(projectId, jobId, candidate, ex.Message));
            }
        }

        return suggestions;
    }

    private static object ToAiInput(PhraseCandidate candidate)
    {
        return new
        {
            source = candidate.SourceText,
            count = candidate.OccurrenceCount,
            contexts = candidate.SampleContexts
        };
    }

    private static GlossarySuggestion CreateErrorSuggestion(string projectId, string jobId, PhraseCandidate candidate, string message)
    {
        return new GlossarySuggestion
        {
            ProjectId = projectId,
            JobId = jobId,
            SourceText = candidate.SourceText,
            Status = GlossarySuggestionStatus.Error,
            OccurrenceCount = candidate.OccurrenceCount,
            SampleContexts = candidate.SampleContexts,
            Note = message
        };
    }
}
