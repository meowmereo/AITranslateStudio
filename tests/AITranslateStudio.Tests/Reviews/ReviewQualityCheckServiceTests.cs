using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Reviews;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Core.Reviews;
using FluentAssertions;

namespace AITranslateStudio.Tests.Reviews;

public sealed class ReviewQualityCheckServiceTests
{
    [Fact]
    public void CheckText_Should_FindResidualChineseRunsWithLineAndSnippet()
    {
        var service = new ReviewQualityCheckService(new FakeReviewService([]));

        var result = service.CheckText(1, "Chapter One", "Da dich.\nCon sot 萧炎 o day.");

        result.CheckedChapterCount.Should().Be(1);
        result.Issues.Should().ContainSingle();
        result.Issues[0].ChapterNumber.Should().Be(1);
        result.Issues[0].LineNumber.Should().Be(2);
        result.Issues[0].MatchedText.Should().Be("萧炎");
        result.Issues[0].Snippet.Should().Contain("Con sot");
    }

    [Fact]
    public async Task CheckAllAsync_Should_ScanReviewQueueChapters()
    {
        var chapters = new[]
        {
            new ReviewChapter { ChapterNumber = 1, Title = "Clean", Status = ReviewChapterStatus.Translated },
            new ReviewChapter { ChapterNumber = 2, Title = "Dirty", Status = ReviewChapterStatus.Reviewing }
        };
        var service = new ReviewQualityCheckService(new FakeReviewService(chapters)
        {
            TextByChapter =
            {
                [1] = "Ban dich sach.",
                [2] = "Van con 云岚宗."
            }
        });

        var result = await service.CheckAllAsync(new ProjectWorkspace("unused", new ProjectMetadata { Title = "QC" }));

        result.CheckedChapterCount.Should().Be(2);
        result.Issues.Should().ContainSingle(issue => issue.ChapterNumber == 2 && issue.MatchedText == "云岚宗");
    }

    private sealed class FakeReviewService : IReviewService
    {
        private readonly IReadOnlyList<ReviewChapter> _chapters;

        public FakeReviewService(IReadOnlyList<ReviewChapter> chapters)
        {
            _chapters = chapters;
        }

        public Dictionary<int, string> TextByChapter { get; } = [];

        public Task<IReadOnlyList<ReviewChapter>> LoadReviewQueueAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_chapters);
        }

        public Task<ReviewChapter?> LoadReviewChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_chapters.FirstOrDefault(chapter => chapter.ChapterNumber == chapterNumber));
        }

        public Task<string> LoadDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(TextByChapter.TryGetValue(chapterNumber, out var text) ? text : string.Empty);
        }

        public Task<ReviewChapter> SaveDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, string text, ReviewVersionType versionType = ReviewVersionType.ManualEdit, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewChapter> MarkReviewingAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewChapter> RejectChapterAsync(ProjectWorkspace workspace, int chapterNumber, string reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewChapter> ReopenChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewChapter> ApproveChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<ReviewVersion>> LoadVersionsAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewVersion> CreateVersionAsync(ProjectWorkspace workspace, int chapterNumber, ReviewVersionType versionType, string notes = "", string author = "AI Translate Studio", CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewChapter> RestoreVersionAsync(ProjectWorkspace workspace, int chapterNumber, Guid versionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task DeleteReviewChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task ClearReviewQueueAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewPatch> CreatePatchAsync(ProjectWorkspace workspace, ReviewPatch patch, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewPatch> UpdatePatchAsync(ProjectWorkspace workspace, ReviewPatch patch, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<ReviewPatch>> LoadPatchesAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewPatchPreview> PreviewPatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewPatch> AcceptPatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ReviewPatch> RejectPatchAsync(ProjectWorkspace workspace, Guid patchId, string reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task DeletePatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
