using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Reviews;

namespace AITranslateStudio.Application.Reviews;

public interface IReviewService
{
    Task<IReadOnlyList<ReviewChapter>> LoadReviewQueueAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);

    Task<ReviewChapter?> LoadReviewChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<string> LoadDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<ReviewChapter> SaveDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, string text, ReviewVersionType versionType = ReviewVersionType.ManualEdit, CancellationToken cancellationToken = default);

    Task<ReviewChapter> ApproveChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReviewVersion>> LoadVersionsAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);
}
