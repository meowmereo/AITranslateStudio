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
        var normalizedProviderId = NormalizeProviderId(providerId);
        return _providers.FirstOrDefault(provider => string.Equals(provider.Descriptor.ProviderId, normalizedProviderId, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Provider '{providerId}' is not registered.");
    }

    private static string NormalizeProviderId(string providerId)
    {
        return string.Equals(providerId, "openai.compat", StringComparison.OrdinalIgnoreCase)
            ? "openai"
            : providerId;
    }
}
