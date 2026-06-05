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
    private readonly IProviderRegistry _providerRegistry;
    private readonly IProviderKeySelector _keySelector;
    private readonly IAppSettingsService _settingsService;

    public ProviderTranslationPipeline(
        IDictionaryService dictionaryService,
        ITranslationPromptBuilder promptBuilder,
        ITranslationOutputValidator outputValidator,
        IProviderRegistry providerRegistry,
        IProviderKeySelector keySelector,
        IAppSettingsService settingsService)
    {
        _dictionaryService = dictionaryService;
        _promptBuilder = promptBuilder;
        _outputValidator = outputValidator;
        _providerRegistry = providerRegistry;
        _keySelector = keySelector;
        _settingsService = settingsService;
    }

    public async Task<TranslationPipelineResult> TranslateSegmentAsync(TranslationPipelineRequest request, CancellationToken cancellationToken = default)
    {
        var protection = await _dictionaryService.ProtectAsync(request.Workspace, request.SourceText, cancellationToken).ConfigureAwait(false);
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var prompt = _promptBuilder.Build(new TranslationPromptRequest
        {
            ProtectedSourceText = protection.ProtectedText,
            GlossaryEntries = protection.Matches.Select(match => match.Entry).Concat(protection.Hints).ToArray(),
            StylePrompt = settings.TranslationStylePrompt
        });
        var provider = _providerRegistry.GetProvider(request.ProviderProfile.ProviderId);
        var key = _keySelector.SelectKey(request.ProviderProfile);
        var warnings = new List<string>();

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var response = await provider.TranslateAsync(new TranslationProviderRequest
            {
                SourceText = protection.ProtectedText,
                Prompt = prompt.FullPrompt,
                Profile = request.ProviderProfile,
                KeyReference = key,
                Metadata = new Dictionary<string, string>
                {
                    ["pipeline"] = "translation",
                    ["attempt"] = attempt.ToString(),
                    ["glossaryEntryCount"] = prompt.DynamicGlossary.Length == 0 ? "0" : protection.Matches.Count.ToString()
                }
            }, cancellationToken).ConfigureAwait(false);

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
