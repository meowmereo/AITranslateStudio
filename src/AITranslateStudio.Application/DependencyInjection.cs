using Microsoft.Extensions.DependencyInjection;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Prompts;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Translation;

namespace AITranslateStudio.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<IProjectService, ProjectService>();
        services.AddSingleton<IProviderRegistry, ProviderRegistry>();
        services.AddSingleton<IProviderKeySelector, ProviderKeySelector>();
        services.AddSingleton<IProviderProfileService, ProviderProfileService>();
        services.AddSingleton<ITranslationPromptBuilder, TranslationPromptBuilder>();
        services.AddSingleton<ITranslationOutputValidator, TranslationOutputValidator>();
        return services;
    }
}
