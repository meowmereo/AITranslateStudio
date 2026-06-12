using AITranslateStudio.Core.Providers;
using System.Text.Json;

namespace AITranslateStudio.Application.Providers;

public static class ProviderProfileRuntimeOptions
{
    public static bool IsApiKeyRequired(ProviderProfile profile)
    {
        if (!string.Equals(profile.ProviderId, "openai", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(profile.ProviderId, "openai.compat", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(profile.SettingsJson))
        {
            return true;
        }

        try
        {
            using var document = JsonDocument.Parse(profile.SettingsJson);
            return !document.RootElement.TryGetProperty("apiKeyRequired", out var apiKeyRequired)
                || apiKeyRequired.ValueKind != JsonValueKind.False;
        }
        catch
        {
            return true;
        }
    }
}
