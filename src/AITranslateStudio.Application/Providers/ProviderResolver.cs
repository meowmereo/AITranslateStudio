using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public sealed class ProviderResolver : IProviderResolver
{
    private readonly IProviderRegistry _providerRegistry;

    public ProviderResolver(IProviderRegistry providerRegistry)
    {
        _providerRegistry = providerRegistry;
    }

    public ITranslationProvider Resolve(ProviderProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.ProviderId))
        {
            throw new InvalidOperationException("Provider profile has no provider ID.");
        }

        try
        {
            return _providerRegistry.GetProvider(profile.ProviderId);
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException($"Provider profile '{profile.Name}' references unsupported providerId '{profile.ProviderId}'.", ex);
        }
    }
}
