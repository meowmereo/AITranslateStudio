using AITranslateStudio.Application.Providers;
using AITranslateStudio.Providers.Mock;
using Microsoft.Extensions.DependencyInjection;

namespace AITranslateStudio.Providers;

public static class DependencyInjection
{
    public static IServiceCollection AddProviderServices(this IServiceCollection services)
    {
        services.AddHttpClient();
        services.AddSingleton<MockAiTranslationProvider>();
        services.AddSingleton<MockMachineTranslationProvider>();
        services.AddSingleton<IAiTranslationProvider>(provider => provider.GetRequiredService<MockAiTranslationProvider>());
        services.AddSingleton<IMachineTranslationProvider>(provider => provider.GetRequiredService<MockMachineTranslationProvider>());
        services.AddSingleton<ITranslationProvider>(provider => provider.GetRequiredService<MockAiTranslationProvider>());
        services.AddSingleton<ITranslationProvider>(provider => provider.GetRequiredService<MockMachineTranslationProvider>());
        return services;
    }
}
