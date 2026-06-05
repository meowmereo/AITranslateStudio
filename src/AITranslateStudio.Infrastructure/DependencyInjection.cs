using AITranslateStudio.Application.Settings;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Infrastructure.Projects;
using AITranslateStudio.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace AITranslateStudio.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddSingleton<IAppSettingsService, JsonAppSettingsService>();
        services.AddSingleton<IProjectStorage, FileSystemProjectStorage>();
        return services;
    }
}
