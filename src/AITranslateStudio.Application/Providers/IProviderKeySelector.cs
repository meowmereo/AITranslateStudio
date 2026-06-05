using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public interface IProviderKeySelector
{
    ProviderKeyReference? SelectKey(ProviderProfile profile, IReadOnlySet<Guid>? failedKeyIds = null);
}
