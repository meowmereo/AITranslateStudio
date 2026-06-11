using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public interface IProviderCatalogService
{
    IReadOnlyList<ProviderCatalog> GetCatalogs();
}
