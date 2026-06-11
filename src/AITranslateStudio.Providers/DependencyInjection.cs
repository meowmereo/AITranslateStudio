using AITranslateStudio.Application.Providers;
using AITranslateStudio.Providers.Baidu;
using AITranslateStudio.Providers.Gemini;
using AITranslateStudio.Providers.Mock;
using AITranslateStudio.Providers.OpenAI;
using Microsoft.Extensions.DependencyInjection;

namespace AITranslateStudio.Providers;

public static class DependencyInjection
{
    public static IServiceCollection AddProviderServices(this IServiceCollection services)
    {
        services.AddHttpClient();
        services.AddSingleton<OpenAiCompatibleTranslationProvider>();
        services.AddSingleton<GeminiTranslationProvider>();
        services.AddSingleton<BaiduTranslateProvider>();
        services.AddSingleton<MockTranslationProvider>();
        services.AddSingleton<IAiTranslationProvider>(provider => provider.GetRequiredService<OpenAiCompatibleTranslationProvider>());
        services.AddSingleton<IAiTranslationProvider>(provider => provider.GetRequiredService<GeminiTranslationProvider>());
        services.AddSingleton<IAiTranslationProvider>(provider => provider.GetRequiredService<MockTranslationProvider>());
        services.AddSingleton<IMachineTranslationProvider>(provider => provider.GetRequiredService<BaiduTranslateProvider>());
        services.AddSingleton<ITranslationProvider>(provider => provider.GetRequiredService<OpenAiCompatibleTranslationProvider>());
        services.AddSingleton<ITranslationProvider>(provider => provider.GetRequiredService<GeminiTranslationProvider>());
        services.AddSingleton<ITranslationProvider>(provider => provider.GetRequiredService<BaiduTranslateProvider>());
        services.AddSingleton<ITranslationProvider>(provider => provider.GetRequiredService<MockTranslationProvider>());
        return services;
    }
}
