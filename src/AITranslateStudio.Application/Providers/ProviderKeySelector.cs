using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public sealed class ProviderKeySelector : IProviderKeySelector
{
    public ProviderKey? SelectKey(ProviderProfile profile, IReadOnlySet<Guid>? failedKeyIds = null, DateTimeOffset? nowUtc = null)
    {
        ArgumentNullException.ThrowIfNull(profile);

        failedKeyIds ??= new HashSet<Guid>();
        nowUtc ??= DateTimeOffset.UtcNow;

        return profile.KeyPool
            .Where(key => key.IsEnabled
                && !failedKeyIds.Contains(key.Id)
                && (key.CooldownUntilUtc is null || key.CooldownUntilUtc <= nowUtc.Value))
            .OrderBy(key => key.Priority)
            .ThenBy(key => key.DisplayName, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }
}
