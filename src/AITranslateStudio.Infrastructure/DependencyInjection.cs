using AITranslateStudio.Application.Settings;
using AITranslateStudio.Application.Chapters;
using AITranslateStudio.Application.Diagnostics;
using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.Exporting;
using AITranslateStudio.Application.Importing;
using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.PreTranslation;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Reviews;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Application.Translation;
using AITranslateStudio.Application.Stabilization;
using AITranslateStudio.Infrastructure.Chapters;
using AITranslateStudio.Infrastructure.Dictionaries;
using AITranslateStudio.Infrastructure.Exporting;
using AITranslateStudio.Infrastructure.Importing;
using AITranslateStudio.Infrastructure.Jobs;
using AITranslateStudio.Infrastructure.Projects;
using AITranslateStudio.Infrastructure.PreTranslation;
using AITranslateStudio.Infrastructure.Providers;
using AITranslateStudio.Infrastructure.Reviews;
using AITranslateStudio.Infrastructure.Segments;
using AITranslateStudio.Infrastructure.Settings;
using AITranslateStudio.Infrastructure.Stabilization;
using AITranslateStudio.Infrastructure.Translation;
using Microsoft.Extensions.DependencyInjection;

namespace AITranslateStudio.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddSingleton<IAppSettingsService, JsonAppSettingsService>();
        services.AddSingleton<IJobDebugLogSink, JobDebugLogSink>();
        services.AddSingleton<IAppLogService, FileSystemAppLogService>();
        services.AddSingleton<ICrashRecoveryService, FileSystemCrashRecoveryService>();
        services.AddSingleton<IChapterService, FileSystemChapterService>();
        services.AddSingleton<IDictionaryService, FileSystemDictionaryService>();
        services.AddSingleton<IRepeatedPhraseAnalyzer, RepeatedPhraseAnalyzer>();
        services.AddSingleton<IPhraseCandidateFilter, PhraseCandidateFilter>();
        services.AddSingleton<IGlossarySuggestionValidator, GlossarySuggestionValidator>();
        services.AddSingleton<IGlossaryApplyService, GlossaryApplyService>();
        services.AddSingleton<IGlossarySuggestionStore, FileSystemGlossarySuggestionStore>();
        services.AddSingleton<ICustomGlossaryStore, FileSystemCustomGlossaryStore>();
        services.AddSingleton<IEpubExportService, FileSystemEpubExportService>();
        services.AddSingleton<ITextExportService, FileSystemTextExportService>();
#pragma warning disable CA1416
        services.AddSingleton<IProviderSecretProtector, DpapiProviderSecretProtector>();
#pragma warning restore CA1416
        services.AddSingleton<IProviderProfileImportService, DevProviderProfileImportService>();
        services.AddSingleton<IProjectStorage, FileSystemProjectStorage>();
        services.AddSingleton<IProjectSnapshotService, FileSystemProjectSnapshotService>();
        services.AddSingleton<IReviewService, FileSystemReviewService>();
        services.AddSingleton<ISourceImportService, FileSystemSourceImportService>();
        services.AddSingleton<ISegmentService, FileSystemSegmentService>();
        services.AddSingleton<ITranslationPipeline, ProviderTranslationPipeline>();
        services.AddSingleton<ITranslationJobService, FileSystemTranslationJobService>();
        return services;
    }
}
