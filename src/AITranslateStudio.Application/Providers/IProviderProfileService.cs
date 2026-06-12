using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public interface IProviderProfileService
{
    Task<IReadOnlyList<ProviderProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default);

    Task<ProviderProfile> SaveProfileAsync(ProviderProfile profile, CancellationToken cancellationToken = default);

    Task<ProviderProfile> AddProtectedKeyAsync(Guid profileId, string displayName, string secret, int priority, CancellationToken cancellationToken = default);

    Task<ProviderProfile> DeleteKeyAsync(Guid profileId, Guid keyId, CancellationToken cancellationToken = default);

    Task DeleteProfileAsync(Guid profileId, CancellationToken cancellationToken = default);

    Task<ProviderProfile> SaveApiProfileAsync(string providerId, string name, string modelId, string baseUrl, double? temperature = null, int? maxOutputTokens = null, bool apiKeyRequired = true, CancellationToken cancellationToken = default);

    Task<ProviderProfile> SaveApiProfileAsync(Guid? profileId, string providerId, string name, string modelId, string baseUrl, double? temperature = null, int? maxOutputTokens = null, bool apiKeyRequired = true, CancellationToken cancellationToken = default);

    Task<ProviderProfile> SaveOpenAiCompatibleProfileAsync(string name, string modelId, string baseUrl, double? temperature = null, int? maxOutputTokens = null, bool apiKeyRequired = true, CancellationToken cancellationToken = default);

    Task<ProviderProfile> MarkKeyUsedAsync(Guid profileId, Guid keyId, DateTimeOffset usedAtUtc, CancellationToken cancellationToken = default);

    Task<ProviderProfile> MarkKeyFailedAsync(Guid profileId, Guid keyId, string error, DateTimeOffset cooldownUntilUtc, CancellationToken cancellationToken = default);
}
