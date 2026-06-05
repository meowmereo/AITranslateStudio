namespace AITranslateStudio.Application.Providers;

public sealed class ProviderRegistry : IProviderRegistry
{
    private readonly IReadOnlyList<ITranslationProvider> _providers;

    public ProviderRegistry(IEnumerable<ITranslationProvider> providers)
    {
        _providers = providers.OrderBy(provider => provider.Descriptor.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public IReadOnlyList<ProviderDescriptor> GetProviders()
    {
        return _providers.Select(provider => provider.Descriptor).ToList();
    }

    public ITranslationProvider GetProvider(string providerId)
    {
        return _providers.FirstOrDefault(provider => string.Equals(provider.Descriptor.ProviderId, providerId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Provider '{providerId}' is not registered.");
    }
}
