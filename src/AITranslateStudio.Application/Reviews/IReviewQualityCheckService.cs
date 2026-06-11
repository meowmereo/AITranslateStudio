using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Reviews;

namespace AITranslateStudio.Application.Reviews;

public interface IReviewQualityCheckService
{
    ReviewQualityCheckResult CheckText(int chapterNumber, string chapterTitle, string text);

    Task<ReviewQualityCheckResult> CheckChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<ReviewQualityCheckResult> CheckAllAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);
}
