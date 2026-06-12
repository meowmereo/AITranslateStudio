using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.Prompts;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Application.Translation;

namespace AITranslateStudio.Infrastructure.Translation;

public sealed class ProviderTranslationPipeline : ITranslationPipeline
{
    private const int MaxAttempts = 3;

    private readonly IDictionaryService _dictionaryService;
    private readonly ITranslationPromptBuilder _promptBuilder;
    private readonly ITranslationOutputValidator _outputValidator;
    private readonly IProviderResolver _providerResolver;
    private readonly IProviderKeySelector _keySelector;
    private readonly IProviderProfileService _providerProfileService;
    private readonly IAppSettingsService _settingsService;

    public ProviderTranslationPipeline(
        IDictionaryService dictionaryService,
        ITranslationPromptBuilder promptBuilder,
        ITranslationOutputValidator outputValidator,
        IProviderResolver providerResolver,
        IProviderKeySelector keySelector,
        IProviderProfileService providerProfileService,
        IAppSettingsService settingsService)
    {
        _dictionaryService = dictionaryService;
        _promptBuilder = promptBuilder;
        _outputValidator = outputValidator;
        _providerResolver = providerResolver;
        _keySelector = keySelector;
        _providerProfileService = providerProfileService;
        _settingsService = settingsService;
    }

    public async Task<TranslationPipelineResult> TranslateSegmentAsync(TranslationPipelineRequest request, CancellationToken cancellationToken = default)
    {
        var protection = await _dictionaryService.ProtectAsync(request.Workspace, request.SourceText, cancellationToken).ConfigureAwait(false);
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var promptProfile = request.PromptProfile;
        var prompt = _promptBuilder.Build(new TranslationPromptRequest
        {
            ProtectedSourceText = protection.ProtectedText,
            GlossaryEntries = protection.Matches.Select(match => match.Entry).Concat(protection.Hints).ToArray(),
            StylePrompt = string.IsNullOrWhiteSpace(promptProfile.StylePrompt) ? settings.TranslationStylePrompt : promptProfile.StylePrompt,
            SourceLanguage = promptProfile.SourceLanguage,
            TargetLanguage = promptProfile.TargetLanguage,
            Genre = promptProfile.Genre,
            TerminologyRules = promptProfile.TerminologyRules,
            OutputRules = promptProfile.OutputRules
        });
        var provider = _providerResolver.Resolve(request.ProviderProfile);
        var warnings = new List<string>();
        var failedKeyIds = new HashSet<Guid>();
        var activeProfile = request.ProviderProfile;
        var keyRequired = ProviderProfileRuntimeOptions.IsApiKeyRequired(activeProfile);

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var key = _keySelector.SelectKey(activeProfile, failedKeyIds);
            if (keyRequired && key is null)
            {
                throw new InvalidOperationException($"No enabled provider key is available for profile '{activeProfile.Name}'. Check disabled keys, cooldowns, or key priority.");
            }

            TranslationProviderResponse response;
            try
            {
                response = await provider.TranslateAsync(new TranslationProviderRequest
                {
                    SourceText = protection.ProtectedText,
                    Prompt = prompt.FullPrompt,
                    Profile = activeProfile,
                    KeyReference = key,
                    Temperature = activeProfile.Temperature,
                    MaxOutputTokens = activeProfile.MaxOutputTokens,
                    Metadata = new Dictionary<string, string>
                    {
                        ["pipeline"] = "translation",
                        ["attempt"] = attempt.ToString(),
                        ["glossaryEntryCount"] = prompt.DynamicGlossary.Length == 0 ? "0" : protection.Matches.Count.ToString(),
                        ["sourceLanguage"] = promptProfile.SourceLanguage,
                        ["targetLanguage"] = promptProfile.TargetLanguage
                    }
                }, cancellationToken).ConfigureAwait(false);
                if (key is not null)
                {
                    activeProfile = await _providerProfileService.MarkKeyUsedAsync(activeProfile.Id, key.Id, DateTimeOffset.UtcNow, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (ProviderRequestException ex) when (ex.ShouldTryNextKey && key is not null)
            {
                failedKeyIds.Add(key.Id);
                activeProfile = await _providerProfileService
                    .MarkKeyFailedAsync(activeProfile.Id, key.Id, ex.Message, DateTimeOffset.UtcNow.AddMinutes(10), cancellationToken)
                    .ConfigureAwait(false);
                warnings.Add($"Attempt {attempt}: provider key '{key.DisplayName}' failed with {ex.FailureKind}; trying next key.");
                attempt--;
                continue;
            }

            var validation = _outputValidator.Validate(protection, response.TranslatedText);

            if (validation.IsValid)
            {
                return new TranslationPipelineResult
                {
                    TranslatedText = _dictionaryService.Restore(protection, validation.CleanedText),
                    ProtectedSourceText = protection.ProtectedText,
                    Prompt = prompt,
                    Attempts = attempt,
                    Warnings = warnings.Concat(response.Warnings).ToArray()
                };
            }

            warnings.Add($"Attempt {attempt}: {string.Join(" ", validation.Issues)}");
        }

        throw new InvalidOperationException($"Provider output failed validation after {MaxAttempts} attempts: {warnings.LastOrDefault()}");
    }
}
