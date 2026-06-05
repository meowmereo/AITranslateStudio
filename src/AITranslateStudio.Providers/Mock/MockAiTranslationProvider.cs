using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Providers;
using System.Diagnostics;

namespace AITranslateStudio.Providers.Mock;

public sealed class MockAiTranslationProvider : IAiTranslationProvider
{
    public const string Id = "mock.ai";

    public ProviderDescriptor Descriptor { get; } = new(
        Id,
        "Mock AI Provider",
        ProviderCategory.Ai,
        ProviderCapability.Translation | ProviderCapability.ConnectionTest | ProviderCapability.JsonOutput);

    public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var model = string.IsNullOrWhiteSpace(request.Profile.ModelId) ? "mock-model" : request.Profile.ModelId;
        return Task.FromResult(new ProviderConnectionResult(true, $"Mock provider ready for model '{model}'."));
    }

    public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var stopwatch = Stopwatch.StartNew();
        var model = string.IsNullOrWhiteSpace(request.Profile.ModelId) ? "mock-model" : request.Profile.ModelId;
        var translated = $"[mock:{model}] {request.SourceText}";
        stopwatch.Stop();

        return Task.FromResult(new TranslationProviderResponse
        {
            TranslatedText = translated,
            InputTokens = EstimateTokens(request.SourceText),
            OutputTokens = EstimateTokens(translated),
            Duration = stopwatch.Elapsed
        });
    }

    private static int EstimateTokens(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? 0 : Math.Max(1, text.Length / 4);
    }
}
