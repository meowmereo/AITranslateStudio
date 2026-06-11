using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Reviews;
using AITranslateStudio.Core.Exporting;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Core.Reviews;
using AITranslateStudio.Infrastructure.Exporting;
using FluentAssertions;

namespace AITranslateStudio.Tests.Exporting;

public sealed class FileSystemTextExportServiceTests
{
    [Fact]
    public async Task ExportAsync_Should_ExportApprovedChaptersPerChapterAndMergedInOrder()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var first = await CreateChapterAsync(root, 2, "Chapter Two", "Second text.", ReviewChapterStatus.Approved);
            var second = await CreateChapterAsync(root, 1, "Chapter One", "First text.", ReviewChapterStatus.Approved);
            var service = new FileSystemTextExportService(new FakeReviewService([first, second]));

            var result = await service.ExportAsync(workspace, new TextExportOptions());

            result.ChapterCount.Should().Be(2);
            result.ExportedFiles.Should().HaveCount(3);
            File.ReadAllText(Path.Combine(root, "exports", "txt", "0001-Chapter One.txt")).Should().Be("Chapter One\r\n\r\nFirst text.");
            File.ReadAllText(Path.Combine(root, "exports", "txt", "full_novel.txt")).Should().Be("Chapter One\r\n\r\nFirst text.\r\n\r\nChapter Two\r\n\r\nSecond text.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExportAsync_Should_ExcludeUnapprovedByDefault()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var approved = await CreateChapterAsync(root, 1, "Approved", "Approved text.", ReviewChapterStatus.Approved);
            var reviewing = await CreateChapterAsync(root, 2, "Reviewing", "Draft text.", ReviewChapterStatus.Reviewing);
            var service = new FileSystemTextExportService(new FakeReviewService([approved, reviewing]));

            var result = await service.ExportAsync(workspace, new TextExportOptions { ExportMergedNovel = false });

            result.ChapterCount.Should().Be(1);
            File.Exists(Path.Combine(root, "exports", "txt", "0002-Reviewing.txt")).Should().BeFalse();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExportAsync_Should_ExportAllTranslatedWhenSelected()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var approved = await CreateChapterAsync(root, 1, "Approved", "Approved text.", ReviewChapterStatus.Approved);
            var reviewing = await CreateChapterAsync(root, 2, "Reviewing", "Draft text.", ReviewChapterStatus.Reviewing);
            var customTarget = Path.Combine(root, "custom-export");
            var service = new FileSystemTextExportService(new FakeReviewService([approved, reviewing]));

            var result = await service.ExportAsync(workspace, new TextExportOptions
            {
                Scope = TextExportScope.AllTranslated,
                TargetDirectory = customTarget,
                ExportPerChapterFiles = false,
                ExportMergedNovel = true
            });

            result.ChapterCount.Should().Be(2);
            result.ExportedFiles.Should().ContainSingle(path => Path.GetFileName(path) == "full_novel.txt");
            File.ReadAllText(Path.Combine(customTarget, "full_novel.txt")).Should().Contain("Reviewing\r\n\r\nDraft text.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task<ReviewChapter> CreateChapterAsync(string root, int number, string title, string text, ReviewChapterStatus status)
    {
        var draftPath = Path.Combine(root, "translations", "polished", $"chapter-{number:0000}.txt");
        var finalPath = Path.Combine(root, "translations", "final", $"chapter-{number:0000}.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(draftPath)!);
        Directory.CreateDirectory(Path.GetDirectoryName(finalPath)!);
        await File.WriteAllTextAsync(draftPath, text);

        if (status is ReviewChapterStatus.Approved or ReviewChapterStatus.Exported)
        {
            await File.WriteAllTextAsync(finalPath, text);
        }

        return new ReviewChapter
        {
            ChapterNumber = number,
            Title = title,
            DraftPath = draftPath,
            FinalPath = status is ReviewChapterStatus.Approved or ReviewChapterStatus.Exported ? finalPath : null,
            Status = status
        };
    }

    private static ProjectWorkspace CreateWorkspace(string root)
    {
        return new ProjectWorkspace(root, new ProjectMetadata { Title = "Export Test" });
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Export.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "exports", "txt"));
        Directory.CreateDirectory(Path.Combine(root, "logs"));
        return root;
    }

    private sealed class FakeReviewService : IReviewService
    {
        private readonly IReadOnlyList<ReviewChapter> _chapters;

        public FakeReviewService(IReadOnlyList<ReviewChapter> chapters)
        {
            _chapters = chapters;
        }

        public Task<IReadOnlyList<ReviewChapter>> LoadReviewQueueAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_chapters);
        }

        public Task<ReviewChapter?> LoadReviewChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<string> LoadDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();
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
