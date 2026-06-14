using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.Diagnostics;
using AITranslateStudio.Application.Prompts;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Application.Translation;
using AITranslateStudio.Core.Dictionaries;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Providers;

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
    private readonly IJobDebugLogSink _debugLog;

    public ProviderTranslationPipeline(
        IDictionaryService dictionaryService,
        ITranslationPromptBuilder promptBuilder,
        ITranslationOutputValidator outputValidator,
        IProviderResolver providerResolver,
        IProviderKeySelector keySelector,
        IProviderProfileService providerProfileService,
        IAppSettingsService settingsService,
        IJobDebugLogSink? debugLog = null)
    {
        _dictionaryService = dictionaryService;
        _promptBuilder = promptBuilder;
        _outputValidator = outputValidator;
        _providerResolver = providerResolver;
        _keySelector = keySelector;
        _providerProfileService = providerProfileService;
        _settingsService = settingsService;
        _debugLog = debugLog ?? new JobDebugLogSink();
    }

    public async Task<TranslationPipelineResult> TranslateSegmentAsync(TranslationPipelineRequest request, CancellationToken cancellationToken = default)
    {
        var protection = await _dictionaryService.ProtectAsync(request.Workspace, request.SourceText, cancellationToken).ConfigureAwait(false);
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var promptProfile = request.PromptProfile;
        var provider = _providerResolver.Resolve(request.ProviderProfile);
        var usesPrompt = UsesPrompt(request.ProviderProfile, provider);
        var prompt = usesPrompt
            ? BuildPrompt(request, protection, settings, promptProfile)
            : new TranslationPrompt
            {
                SourceText = protection.ProtectedText
            };
        var warnings = new List<string>();
        var failedKeyIds = new HashSet<Guid>();
        var activeProfile = request.ProviderProfile;
        var keyRequired = ProviderProfileRuntimeOptions.IsApiKeyRequired(activeProfile);
        await WriteDebugAsync(request, "pipeline", "Provider request prepared.", $"ProtectedChars={protection.ProtectedText.Length} GlossaryMatches={protection.Matches.Count} Provider={activeProfile.Name} Model={activeProfile.ModelId} PromptMode={(usesPrompt ? "AI" : "MachineTranslation")}", cancellationToken).ConfigureAwait(false);

        var providerAttemptLimit = Math.Clamp(request.ProviderAttemptLimit, 1, MaxAttempts);
        for (var attempt = 1; attempt <= providerAttemptLimit; attempt++)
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
                await WriteDebugAsync(request, "provider", $"Calling provider attempt {attempt}/{providerAttemptLimit}.", $"Provider={activeProfile.Name} Model={activeProfile.ModelId} Key={(key?.DisplayName ?? "(no key)")}", cancellationToken).ConfigureAwait(false);
                response = await provider.TranslateAsync(new TranslationProviderRequest
                {
                    SourceText = protection.ProtectedText,
                    Prompt = usesPrompt ? prompt.InstructionPrompt : string.Empty,
                    Profile = activeProfile,
                    KeyReference = key,
                    Temperature = activeProfile.Temperature,
                    MaxOutputTokens = activeProfile.MaxOutputTokens,
                    Metadata = new Dictionary<string, string>
                    {
                        ["pipeline"] = "translation",
                        ["attempt"] = attempt.ToString(),
                        ["providerCategory"] = provider.Descriptor.Category.ToString(),
                        ["promptMode"] = usesPrompt ? "AI" : "MachineTranslation",
                        ["glossaryEntryCount"] = usesPrompt && prompt.DynamicGlossary.Length == 0 ? "0" : protection.Matches.Count.ToString(),
                        ["sourceLanguage"] = promptProfile.SourceLanguage,
                        ["targetLanguage"] = promptProfile.TargetLanguage
                    }
                }, cancellationToken).ConfigureAwait(false);
                if (key is not null)
                {
                    activeProfile = await _providerProfileService.MarkKeyUsedAsync(activeProfile.Id, key.Id, DateTimeOffset.UtcNow, cancellationToken).ConfigureAwait(false);
                }
                await WriteDebugAsync(request, "provider", "Provider response received.", $"InputTokens={response.InputTokens} OutputTokens={response.OutputTokens} Duration={response.Duration.TotalSeconds:N2}s Warnings={string.Join(" | ", response.Warnings)}", cancellationToken).ConfigureAwait(false);
            }
            catch (ProviderRequestException ex) when (ex.ShouldTryNextKey && key is not null)
            {
                failedKeyIds.Add(key.Id);
                activeProfile = await _providerProfileService
                    .MarkKeyFailedAsync(activeProfile.Id, key.Id, ex.Message, DateTimeOffset.UtcNow.AddMinutes(10), cancellationToken)
                    .ConfigureAwait(false);
                warnings.Add($"Attempt {attempt}: provider key '{key.DisplayName}' failed with {ex.FailureKind}; trying next key.");
                await WriteDebugAsync(request, "key", $"Provider key '{key.DisplayName}' failed with {ex.FailureKind}; trying next key.", ex.Message, cancellationToken).ConfigureAwait(false);
                attempt--;
                continue;
            }

            var validation = _outputValidator.Validate(protection, response.TranslatedText);

            if (validation.IsValid)
            {
                await WriteDebugAsync(request, "validation", "Provider output passed validation.", $"Attempts={attempt}", cancellationToken).ConfigureAwait(false);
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
            await WriteDebugAsync(request, "validation", $"Provider output failed validation on attempt {attempt}.", string.Join(" ", validation.Issues), cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException($"Provider output failed validation after {providerAttemptLimit} attempt(s): {warnings.LastOrDefault()}");
    }

    private static bool UsesPrompt(ProviderProfile profile, ITranslationProvider provider)
    {
        return provider.Descriptor.Category != ProviderCategory.MachineTranslation
            && profile.Category != ProviderCategory.MachineTranslation;
    }

    private TranslationPrompt BuildPrompt(TranslationPipelineRequest request, DictionaryProtectionResult protection, AppSettings settings, PromptProfile promptProfile)
    {
        if (!string.IsNullOrWhiteSpace(request.PromptOverride))
        {
            var prompt = request.PromptOverride.Trim();
            return new TranslationPrompt
            {
                CorePrompt = prompt,
                SourceText = protection.ProtectedText,
                InstructionPrompt = prompt,
                FullPrompt = $"{prompt}{Environment.NewLine}{Environment.NewLine}# Source{Environment.NewLine}{protection.ProtectedText}"
            };
        }

        return _promptBuilder.Build(new TranslationPromptRequest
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
    }

    private Task WriteDebugAsync(TranslationPipelineRequest request, string category, string message, string? detail, CancellationToken cancellationToken)
    {
        var prefix = request.SegmentIndex is null
            ? string.Empty
            : $"Segment {request.SegmentIndex:0000}";
        var chapter = string.IsNullOrWhiteSpace(request.ChapterSourceFilePath)
            ? string.Empty
            : Path.GetFileName(request.ChapterSourceFilePath);
        var header = string.IsNullOrWhiteSpace(prefix)
            ? message
            : $"{prefix} {message}";

        return _debugLog.WriteAsync(new JobDebugEvent
        {
            JobId = request.JobId,
            Category = category,
            Message = header,
            Detail = string.IsNullOrWhiteSpace(chapter) ? detail : $"Chapter={chapter}{Environment.NewLine}{detail}"
        }, cancellationToken);
    }
}
