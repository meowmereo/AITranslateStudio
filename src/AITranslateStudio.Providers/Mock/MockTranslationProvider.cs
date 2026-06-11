using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Providers.Mock;

public sealed class MockTranslationProvider : IAiTranslationProvider
{
    public const string Id = "mock.ai";

    public ProviderDescriptor Descriptor { get; } = new(
        Id,
        "Mock Provider",
        ProviderCategory.Ai,
        ProviderCapability.Translation | ProviderCapability.ConnectionTest,
        IsSimulation: true);

    public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new ProviderConnectionResult(true, "Mock provider is available for tests and queue simulation."));
    }

    public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(new TranslationProviderResponse
        {
            TranslatedText = $"[mock:{request.Profile.ModelId}] {request.SourceText}",
            InputTokens = EstimateTokens(request.SourceText),
            OutputTokens = EstimateTokens(request.SourceText)
        });
    }

    private static int EstimateTokens(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? 0 : Math.Max(1, text.Length / 4);
    }
}
