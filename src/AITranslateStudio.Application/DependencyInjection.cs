using Microsoft.Extensions.DependencyInjection;
using AITranslateStudio.Application.Projects;

namespace AITranslateStudio.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<IProjectService, ProjectService>();
        return services;
    }
}
