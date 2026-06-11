using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public interface IProviderResolver
{
    ITranslationProvider Resolve(ProviderProfile profile);
}
