using AITranslateStudio.Application.Providers;

namespace AITranslateStudio.App.ViewModels;

public sealed class ProviderRowViewModel
{
    public ProviderRowViewModel(ProviderDescriptor descriptor)
    {
        ProviderId = descriptor.ProviderId;
        DisplayName = descriptor.DisplayName;
        Category = descriptor.Category.ToString();
        Capabilities = descriptor.Capabilities.ToString();
    }

    public ProviderRowViewModel(AITranslateStudio.Core.Providers.ProviderProfile profile)
    {
        ProviderId = profile.ProviderId;
        DisplayName = profile.Name;
        Category = profile.Category.ToString();
        Capabilities = $"{profile.ModelId} | Keys: {profile.KeyPool.Count}";
        ProfileId = profile.Id;
        Profile = profile;
    }

    public Guid? ProfileId { get; }

    public AITranslateStudio.Core.Providers.ProviderProfile? Profile { get; }

    public string ProviderId { get; }

    public string DisplayName { get; }

    public string Category { get; }

    public string Capabilities { get; }
}
