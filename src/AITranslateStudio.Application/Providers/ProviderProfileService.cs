using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core.Providers;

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

        var keyReference = new ProviderKeyReference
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

    public async Task<ProviderProfile> EnsureMockProfileAsync(string modelId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            throw new ArgumentException("Model ID cannot be empty.", nameof(modelId));
        }

        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var existingProfile = settings.ProviderProfiles.FirstOrDefault(profile => string.Equals(profile.ProviderId, "mock.ai", StringComparison.OrdinalIgnoreCase));

        if (existingProfile is not null)
        {
            var updatedProfile = existingProfile with { ModelId = modelId.Trim() };
            await SaveProfileAsync(updatedProfile, cancellationToken).ConfigureAwait(false);
            return updatedProfile;
        }

        var profile = new ProviderProfile
        {
            Name = "Mock AI",
            ProviderId = "mock.ai",
            Category = ProviderCategory.Ai,
            ModelId = modelId.Trim(),
            Priority = 1
        };

        await SaveProfileAsync(profile, cancellationToken).ConfigureAwait(false);
        return profile;
    }
}
