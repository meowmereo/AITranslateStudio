using Microsoft.Extensions.DependencyInjection;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Providers;

namespace AITranslateStudio.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<IProjectService, ProjectService>();
        services.AddSingleton<IProviderRegistry, ProviderRegistry>();
        services.AddSingleton<IProviderKeySelector, ProviderKeySelector>();
        services.AddSingleton<IProviderProfileService, ProviderProfileService>();
        return services;
    }
}
