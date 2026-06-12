using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Core.Jobs;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Jobs;

public interface ITranslationJobService
{
    Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, PromptProfile promptProfile, CancellationToken cancellationToken = default);

    Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, CancellationToken cancellationToken = default);

    Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, JobExecutionOptions executionOptions, CancellationToken cancellationToken = default);

    Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, IReadOnlyList<string> chapterSourceFilePaths, ProviderProfile providerProfile, PromptProfile promptProfile, CancellationToken cancellationToken = default);

    Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, IReadOnlyList<string> chapterSourceFilePaths, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, CancellationToken cancellationToken = default);

    Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, IReadOnlyList<string> chapterSourceFilePaths, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, JobExecutionOptions executionOptions, CancellationToken cancellationToken = default);

    Task<TranslationJob?> LoadJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TranslationJob>> LoadJobsAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);

    Task<TranslationJob> RunJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);

    Task<TranslationJob> PauseJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);

    Task<TranslationJob> ResumeJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);

    Task<TranslationJob> CancelJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);

    Task DeleteJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);
}
