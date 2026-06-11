namespace AITranslateStudio.Core.Providers;

public sealed record ProviderCatalog
{
    public string ProviderId { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public ProviderCategory Category { get; init; }

    public ProviderCapability Capabilities { get; init; }

    public bool IsSimulation { get; init; }
}
