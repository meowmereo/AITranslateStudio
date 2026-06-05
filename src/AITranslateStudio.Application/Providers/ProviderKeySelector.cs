using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public sealed class ProviderKeySelector : IProviderKeySelector
{
    public ProviderKeyReference? SelectKey(ProviderProfile profile, IReadOnlySet<Guid>? failedKeyIds = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        failedKeyIds ??= new HashSet<Guid>();

        return profile.KeyPool
            .Where(key => key.IsEnabled && !failedKeyIds.Contains(key.Id))
            .OrderBy(key => key.Priority)
            .ThenBy(key => key.DisplayName, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }
}
