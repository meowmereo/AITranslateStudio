using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public interface IProviderProfileService
{
    Task<IReadOnlyList<ProviderProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default);

    Task<ProviderProfile> SaveProfileAsync(ProviderProfile profile, CancellationToken cancellationToken = default);

    Task<ProviderProfile> AddProtectedKeyAsync(Guid profileId, string displayName, string secret, int priority, CancellationToken cancellationToken = default);

    Task<ProviderProfile> EnsureMockProfileAsync(string modelId, CancellationToken cancellationToken = default);
}
