using AITranslateStudio.Application.Settings;
using AITranslateStudio.Application.Chapters;
using AITranslateStudio.Application.Importing;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Infrastructure.Chapters;
using AITranslateStudio.Infrastructure.Importing;
using AITranslateStudio.Infrastructure.Projects;
using AITranslateStudio.Infrastructure.Providers;
using AITranslateStudio.Infrastructure.Segments;
using AITranslateStudio.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace AITranslateStudio.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddSingleton<IAppSettingsService, JsonAppSettingsService>();
        services.AddSingleton<IChapterService, FileSystemChapterService>();
#pragma warning disable CA1416
        services.AddSingleton<IProviderSecretProtector, DpapiProviderSecretProtector>();
#pragma warning restore CA1416
        services.AddSingleton<IProjectStorage, FileSystemProjectStorage>();
        services.AddSingleton<ISourceImportService, FileSystemSourceImportService>();
        services.AddSingleton<ISegmentService, FileSystemSegmentService>();
        return services;
    }
}
