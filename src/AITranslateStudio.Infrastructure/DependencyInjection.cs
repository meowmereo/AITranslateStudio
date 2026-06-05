using AITranslateStudio.Application.Settings;
using AITranslateStudio.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace AITranslateStudio.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddSingleton<IAppSettingsService, JsonAppSettingsService>();
        return services;
    }
}
