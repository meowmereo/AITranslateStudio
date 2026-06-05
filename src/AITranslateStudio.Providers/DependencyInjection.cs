using Microsoft.Extensions.DependencyInjection;

namespace AITranslateStudio.Providers;

public static class DependencyInjection
{
    public static IServiceCollection AddProviderServices(this IServiceCollection services)
    {
        services.AddHttpClient();
        return services;
    }
}
