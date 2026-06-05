namespace AITranslateStudio.Application.Providers;

public interface IProviderRegistry
{
    IReadOnlyList<ProviderDescriptor> GetProviders();

    ITranslationProvider GetProvider(string providerId);
}
