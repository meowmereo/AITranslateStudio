using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Jobs;
using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Jobs;

public interface ITranslationJobService
{
    Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, CancellationToken cancellationToken = default);

    Task<TranslationJob?> LoadJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TranslationJob>> LoadJobsAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);

    Task<TranslationJob> RunJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);

    Task<TranslationJob> PauseJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);

    Task<TranslationJob> ResumeJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);

    Task<TranslationJob> CancelJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default);
}
