using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public sealed record ProviderDescriptor(
    string ProviderId,
    string DisplayName,
    ProviderCategory Category,
    ProviderCapability Capabilities);
