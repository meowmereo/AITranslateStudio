using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core.Providers;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AITranslateStudio.Application.Providers;

public sealed class ProviderProfileService : IProviderProfileService
{
    private readonly IAppSettingsService _settingsService;
    private readonly IProviderSecretProtector _secretProtector;

    public ProviderProfileService(IAppSettingsService settingsService, IProviderSecretProtector secretProtector)
    {
        _settingsService = settingsService;
        _secretProtector = secretProtector;
    }

    public async Task<IReadOnlyList<ProviderProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        return settings.ProviderProfiles;
    }

    public async Task<ProviderProfile> SaveProfileAsync(ProviderProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var profiles = settings.ProviderProfiles
            .Where(existing => existing.Id != profile.Id)
            .Append(profile)
            .OrderBy(existing => existing.Priority)
            .ThenBy(existing => existing.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        await _settingsService.SaveAsync(settings with { ProviderProfiles = profiles }, cancellationToken).ConfigureAwait(false);
        return profile;
    }

    public async Task<ProviderProfile> AddProtectedKeyAsync(Guid profileId, string displayName, string secret, int priority, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Key display name cannot be empty.", nameof(displayName));
        }

        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var profile = settings.ProviderProfiles.FirstOrDefault(existing => existing.Id == profileId)
            ?? throw new InvalidOperationException("Provider profile was not found.");

        var keyReference = new ProviderKey
        {
            DisplayName = displayName.Trim(),
            EncryptedSecretReference = _secretProtector.Protect(secret),
            Priority = priority
        };

        var updatedProfile = profile with
        {
            KeyPool = profile.KeyPool
                .Append(keyReference)
                .OrderBy(key => key.Priority)
                .ThenBy(key => key.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList()
        };

        await SaveProfileAsync(updatedProfile, cancellationToken).ConfigureAwait(false);
        return updatedProfile;
    }

    public async Task DeleteProfileAsync(Guid profileId, CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);

        if (settings.ProviderProfiles.All(profile => profile.Id != profileId))
        {
            throw new InvalidOperationException("Provider profile was not found.");
        }

        var profiles = settings.ProviderProfiles
            .Where(profile => profile.Id != profileId)
            .OrderBy(profile => profile.Priority)
            .ThenBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        await _settingsService.SaveAsync(settings with { ProviderProfiles = profiles }, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ProviderProfile> DeleteKeyAsync(Guid profileId, Guid keyId, CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var profile = settings.ProviderProfiles.FirstOrDefault(existing => existing.Id == profileId)
            ?? throw new InvalidOperationException("Provider profile was not found.");

        if (profile.KeyPool.All(key => key.Id != keyId))
        {
            throw new InvalidOperationException("Provider key was not found.");
        }

        var updatedProfile = profile with
        {
            KeyPool = profile.KeyPool
                .Where(key => key.Id != keyId)
                .OrderBy(key => key.Priority)
                .ThenBy(key => key.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList()
        };

        await SaveProfileAsync(updatedProfile, cancellationToken).ConfigureAwait(false);
        return updatedProfile;
    }

    public async Task<ProviderProfile> SaveApiProfileAsync(string providerId, string name, string modelId, string baseUrl, double? temperature = null, int? maxOutputTokens = null, bool apiKeyRequired = true, CancellationToken cancellationToken = default)
    {
        return await SaveApiProfileAsync(null, providerId, name, modelId, baseUrl, temperature, maxOutputTokens, apiKeyRequired, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ProviderProfile> SaveApiProfileAsync(Guid? profileId, string providerId, string name, string modelId, string baseUrl, double? temperature = null, int? maxOutputTokens = null, bool apiKeyRequired = true, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(providerId))
        {
            throw new ArgumentException("Provider ID cannot be empty.", nameof(providerId));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Profile name cannot be empty.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(modelId))
        {
            throw new ArgumentException("Model ID cannot be empty.", nameof(modelId));
        }

        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out _))
        {
            throw new ArgumentException("Base URL must be an absolute URL.", nameof(baseUrl));
        }

        var normalizedProviderId = NormalizeProviderId(providerId);
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var existingProfile = profileId is null
            ? settings.ProviderProfiles.FirstOrDefault(profile => string.Equals(profile.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
            : settings.ProviderProfiles.FirstOrDefault(profile => profile.Id == profileId.Value)
                ?? throw new InvalidOperationException("Provider profile was not found.");
        var profile = (existingProfile ?? new ProviderProfile
        {
            Name = name.Trim(),
            ProviderId = normalizedProviderId,
            Category = ResolveCategory(normalizedProviderId),
            Priority = settings.ProviderProfiles.Count + 1
        }) with
        {
            Name = name.Trim(),
            ProviderId = normalizedProviderId,
            Category = ResolveCategory(normalizedProviderId),
            ModelId = modelId.Trim(),
            Temperature = temperature,
            MaxOutputTokens = maxOutputTokens,
            SettingsJson = BuildProviderSettingsJson(existingProfile?.SettingsJson, baseUrl, apiKeyRequired)
        };

        await SaveProfileAsync(profile, cancellationToken).ConfigureAwait(false);
        return profile;
    }

    public Task<ProviderProfile> SaveOpenAiCompatibleProfileAsync(string name, string modelId, string baseUrl, double? temperature = null, int? maxOutputTokens = null, bool apiKeyRequired = true, CancellationToken cancellationToken = default)
    {
        return SaveApiProfileAsync("openai", name, modelId, baseUrl, temperature, maxOutputTokens, apiKeyRequired, cancellationToken);
    }

    public Task<ProviderProfile> MarkKeyUsedAsync(Guid profileId, Guid keyId, DateTimeOffset usedAtUtc, CancellationToken cancellationToken = default)
    {
        return UpdateKeyAsync(profileId, keyId, key => key with
        {
            LastUsedAtUtc = usedAtUtc,
            LastError = string.Empty
        }, cancellationToken);
    }

    public Task<ProviderProfile> MarkKeyFailedAsync(Guid profileId, Guid keyId, string error, DateTimeOffset cooldownUntilUtc, CancellationToken cancellationToken = default)
    {
        return UpdateKeyAsync(profileId, keyId, key => key with
        {
            CooldownUntilUtc = cooldownUntilUtc,
            LastError = SanitizeKeyError(error)
        }, cancellationToken);
    }

    private async Task<ProviderProfile> UpdateKeyAsync(Guid profileId, Guid keyId, Func<ProviderKey, ProviderKey> update, CancellationToken cancellationToken)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var profile = settings.ProviderProfiles.FirstOrDefault(existing => existing.Id == profileId)
            ?? throw new InvalidOperationException("Provider profile was not found.");

        if (profile.KeyPool.All(key => key.Id != keyId))
        {
            throw new InvalidOperationException("Provider key was not found.");
        }

        var updatedProfile = profile with
        {
            KeyPool = profile.KeyPool
                .Select(key => key.Id == keyId ? update(key) : key)
                .OrderBy(key => key.Priority)
                .ThenBy(key => key.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList()
        };

        await SaveProfileAsync(updatedProfile, cancellationToken).ConfigureAwait(false);
        return updatedProfile;
    }

    private static string SanitizeKeyError(string error)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            return string.Empty;
        }

        var sanitized = error.ReplaceLineEndings(" ").Trim();
        return sanitized.Length <= 240 ? sanitized : sanitized[..240];
    }

    private static string NormalizeProviderId(string providerId)
    {
        return string.Equals(providerId, "openai.compat", StringComparison.OrdinalIgnoreCase)
            ? "openai"
            : providerId.Trim().ToLowerInvariant();
    }

    private static ProviderCategory ResolveCategory(string providerId)
    {
        return string.Equals(providerId, "baidu", StringComparison.OrdinalIgnoreCase)
            ? ProviderCategory.MachineTranslation
            : ProviderCategory.Ai;
    }

    private static string BuildProviderSettingsJson(string? existingSettingsJson, string baseUrl, bool apiKeyRequired)
    {
        JsonObject settings;
        if (string.IsNullOrWhiteSpace(existingSettingsJson))
        {
            settings = [];
        }
        else
        {
            try
            {
                settings = JsonNode.Parse(existingSettingsJson)?.AsObject() ?? [];
            }
            catch (JsonException)
            {
                settings = [];
            }
        }

        settings["baseUrl"] = baseUrl.Trim().TrimEnd('/');
        settings["apiKeyRequired"] = apiKeyRequired;
        return settings.ToJsonString(new JsonSerializerOptions { WriteIndented = false });
    }
}
