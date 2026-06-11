using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public interface IProviderKeySelector
{
    ProviderKey? SelectKey(ProviderProfile profile, IReadOnlySet<Guid>? failedKeyIds = null, DateTimeOffset? nowUtc = null);
}
