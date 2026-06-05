using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Providers;
using System.Diagnostics;

namespace AITranslateStudio.Providers.Mock;

public sealed class MockMachineTranslationProvider : IMachineTranslationProvider
{
    public const string Id = "mock.mt";

    public ProviderDescriptor Descriptor { get; } = new(
        Id,
        "Mock MT Provider",
        ProviderCategory.MachineTranslation,
        ProviderCapability.Translation | ProviderCapability.ConnectionTest);

    public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new ProviderConnectionResult(true, "Mock machine translation provider ready."));
    }

    public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var stopwatch = Stopwatch.StartNew();
        var translated = $"[mock-mt] {request.SourceText}";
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
