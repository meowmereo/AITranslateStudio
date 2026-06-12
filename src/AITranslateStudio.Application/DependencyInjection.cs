using Microsoft.Extensions.DependencyInjection;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Prompts;
using AITranslateStudio.Application.PreTranslation;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Reviews;
using AITranslateStudio.Application.Translation;

namespace AITranslateStudio.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<IProjectService, ProjectService>();
        services.AddSingleton<IProviderRegistry, ProviderRegistry>();
        services.AddSingleton<IProviderCatalogService, ProviderCatalogService>();
        services.AddSingleton<IProviderResolver, ProviderResolver>();
        services.AddSingleton<IProviderKeySelector, ProviderKeySelector>();
        services.AddSingleton<IProviderProfileService, ProviderProfileService>();
        services.AddSingleton<IPromptProfileService, PromptProfileService>();
        services.AddSingleton<IReviewQualityCheckService, ReviewQualityCheckService>();
        services.AddSingleton<ITranslationPromptBuilder, TranslationPromptBuilder>();
        services.AddSingleton<ITranslationOutputValidator, TranslationOutputValidator>();
        services.AddSingleton<ITranslationPresetService, TranslationPresetService>();
        services.AddSingleton<IAiGlossarySuggestionService, AiGlossarySuggestionService>();
        return services;
    }
}
