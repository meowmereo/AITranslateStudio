namespace AITranslateStudio.Application.Providers;

public interface ITranslationProvider
{
    ProviderDescriptor Descriptor { get; }

    Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default);

    Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default);
}
