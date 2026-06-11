using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public sealed record ProviderDescriptor(
    string ProviderId,
    string DisplayName,
    ProviderCategory Category,
    ProviderCapability Capabilities,
    bool IsSimulation = false)
{
    public ProviderCatalog ToCatalog()
    {
        return new ProviderCatalog
        {
            ProviderId = ProviderId,
            DisplayName = DisplayName,
            Category = Category,
            Capabilities = Capabilities,
            IsSimulation = IsSimulation
        };
    }
}
