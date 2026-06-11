using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Reviews;

namespace AITranslateStudio.Application.Reviews;

public interface IReviewService
{
    Task<IReadOnlyList<ReviewChapter>> LoadReviewQueueAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);

    Task<ReviewChapter?> LoadReviewChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<string> LoadDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<ReviewChapter> SaveDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, string text, ReviewVersionType versionType = ReviewVersionType.ManualEdit, CancellationToken cancellationToken = default);

    Task<ReviewChapter> MarkReviewingAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<ReviewChapter> RejectChapterAsync(ProjectWorkspace workspace, int chapterNumber, string reason, CancellationToken cancellationToken = default);

    Task<ReviewChapter> ReopenChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<ReviewChapter> ApproveChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReviewVersion>> LoadVersionsAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<ReviewVersion> CreateVersionAsync(ProjectWorkspace workspace, int chapterNumber, ReviewVersionType versionType, string notes = "", string author = "AI Translate Studio", CancellationToken cancellationToken = default);

    Task<ReviewChapter> RestoreVersionAsync(ProjectWorkspace workspace, int chapterNumber, Guid versionId, CancellationToken cancellationToken = default);

    Task DeleteReviewChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task ClearReviewQueueAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);

    Task<ReviewPatch> CreatePatchAsync(ProjectWorkspace workspace, ReviewPatch patch, CancellationToken cancellationToken = default);

    Task<ReviewPatch> UpdatePatchAsync(ProjectWorkspace workspace, ReviewPatch patch, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReviewPatch>> LoadPatchesAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default);

    Task<ReviewPatchPreview> PreviewPatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default);

    Task<ReviewPatch> AcceptPatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default);

    Task<ReviewPatch> RejectPatchAsync(ProjectWorkspace workspace, Guid patchId, string reason, CancellationToken cancellationToken = default);

    Task DeletePatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default);
}
