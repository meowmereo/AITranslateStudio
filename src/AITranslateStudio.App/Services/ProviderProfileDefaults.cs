using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.App.Services;

public sealed record ProviderProfileDefault(
    string DisplayName,
    string BaseUrl,
    string ModelId,
    bool RequiresModel,
    bool SupportsGenerationControls,
    bool ApiKeyRequired);

public sealed record ProviderProfilePreset(
    string DisplayName,
    string BaseUrl,
    string ModelId,
    bool ApiKeyRequired);

public static class ProviderProfileDefaults
{
    public static ProviderProfileDefault Resolve(string providerId, IReadOnlyList<ProviderCatalog>? catalogs = null)
    {
        var normalizedProviderId = providerId.Trim().ToLowerInvariant();
        var catalogName = catalogs?.FirstOrDefault(catalog => string.Equals(catalog.ProviderId, providerId, StringComparison.OrdinalIgnoreCase))?.DisplayName;

        return normalizedProviderId switch
        {
            "openai" => new ProviderProfileDefault("OpenAI Compatible", "https://api.openai.com/v1", string.Empty, true, true, true),
            "gemini" => new ProviderProfileDefault("Gemini", "https://generativelanguage.googleapis.com/v1beta", string.Empty, true, true, true),
            "baidu" => new ProviderProfileDefault("Baidu Translate", "https://fanyi-api.baidu.com", "general", false, false, true),
            _ => new ProviderProfileDefault(string.IsNullOrWhiteSpace(catalogName) ? providerId.Trim() : catalogName, string.Empty, string.Empty, true, true, true)
        };
    }

    public static IReadOnlyList<ProviderProfilePreset> GetPresets(string providerId)
    {
        return providerId.Trim().ToLowerInvariant() switch
        {
            "openai" =>
            [
                new ProviderProfilePreset("OpenAI API", "https://api.openai.com/v1", string.Empty, true),
                new ProviderProfilePreset("Ollama Local", "http://localhost:11434/v1", string.Empty, false),
                new ProviderProfilePreset("LM Studio Local", "http://localhost:1234/v1", string.Empty, false),
                new ProviderProfilePreset("Custom Compatible", string.Empty, string.Empty, true)
            ],
            _ => []
        };
    }
}
