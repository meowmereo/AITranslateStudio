using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public sealed class ProviderCatalogService : IProviderCatalogService
{
    private readonly IProviderRegistry _providerRegistry;

    public ProviderCatalogService(IProviderRegistry providerRegistry)
    {
        _providerRegistry = providerRegistry;
    }

    public IReadOnlyList<ProviderCatalog> GetCatalogs()
    {
        return _providerRegistry.GetProviders().Select(provider => provider.ToCatalog()).ToList();
    }
}
