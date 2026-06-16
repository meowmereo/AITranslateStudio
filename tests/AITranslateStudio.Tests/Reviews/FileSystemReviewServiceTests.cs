using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Core.Jobs;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Core.Reviews;
using AITranslateStudio.Infrastructure.Reviews;
using FluentAssertions;

namespace AITranslateStudio.Tests.Reviews;

public sealed class FileSystemReviewServiceTests
{
    [Fact]
    public async Task LoadReviewQueueAsync_Should_CreateDraftFromCompletedJob()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));

            var queue = await service.LoadReviewQueueAsync(workspace);
            var draftText = await service.LoadDraftTextAsync(workspace, 1);

            queue.Should().ContainSingle();
            queue[0].Status.Should().Be(ReviewChapterStatus.Translated);
            queue[0].WordCount.Should().BeGreaterThan(0);
            draftText.Should().Be("Segment one translated.\r\n\r\nSegment two translated.");
            File.Exists(Path.Combine(root, "translations", "polished", "chapter-0001.txt")).Should().BeTrue();
            (await service.LoadVersionsAsync(workspace, 1)).Should().Contain(version => version.VersionType == ReviewVersionType.RawTranslation);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadReviewQueueAsync_Should_CreateDraftsFromCompletedMultiChapterJob()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedMultiChapterJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));

            var queue = await service.LoadReviewQueueAsync(workspace);
            var firstDraftText = await service.LoadDraftTextAsync(workspace, 1);
            var secondDraftText = await service.LoadDraftTextAsync(workspace, 2);

            queue.Should().HaveCount(2);
            queue.Should().Contain(chapter => chapter.ChapterNumber == 1);
            queue.Should().Contain(chapter => chapter.ChapterNumber == 2);
            firstDraftText.Should().Be("Chapter one segment.");
            secondDraftText.Should().Be("Chapter two segment.");
            File.Exists(Path.Combine(root, "translations", "polished", "chapter-0001.txt")).Should().BeTrue();
            File.Exists(Path.Combine(root, "translations", "polished", "chapter-0002.txt")).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SaveDraftTextAsync_Should_WriteManualEditVersionBeforeOverwrite()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));
            await service.LoadReviewQueueAsync(workspace);

            var updated = await service.SaveDraftTextAsync(workspace, 1, "Edited translation.");
            var draftText = await service.LoadDraftTextAsync(workspace, 1);
            var versions = await service.LoadVersionsAsync(workspace, 1);

            updated.Status.Should().Be(ReviewChapterStatus.Reviewing);
            draftText.Should().Be("Edited translation.");
            versions.Should().Contain(version => version.VersionType == ReviewVersionType.ManualEdit);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadReviewQueueAsync_Should_CreateDraftsForNonNumericChapterNames()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var firstChapterPath = Path.Combine(root, "source", "chapters", "prologue.txt");
            var secondChapterPath = Path.Combine(root, "source", "chapters", "extra.txt");
            var job = await CreateCompletedMultiChapterJobAsync(root, firstChapterPath, secondChapterPath);
            var service = new FileSystemReviewService(new FakeJobService([job]));

            var queue = await service.LoadReviewQueueAsync(workspace);
            var firstDraftText = await service.LoadDraftTextAsync(workspace, 1);
            var secondDraftText = await service.LoadDraftTextAsync(workspace, 2);

            queue.Should().HaveCount(2);
            firstDraftText.Should().Be("Chapter one segment.");
            secondDraftText.Should().Be("Chapter two segment.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadReviewQueueAsync_Should_NormalizeTranslatedChapterTitle()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root, "Quyển 1 Chương 5: Sư nương\n\nNội dung đã dịch.");
            var service = new FileSystemReviewService(new FakeJobService([job]));

            var queue = await service.LoadReviewQueueAsync(workspace);

            queue.Should().ContainSingle();
            queue[0].Title.Should().Be("Chương 1: Sư nương");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadReviewQueueAsync_Should_UseJobTranslatedChapterTitleWhenAvailable()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root, "Dòng đầu body không dùng làm title.\n\nNội dung đã dịch.");
            job = job with
            {
                TranslatedChapterTitles = new Dictionary<string, string>
                {
                    [job.ChapterSourceFilePath] = "Chương 1: Sư nương"
                }
            };
            var service = new FileSystemReviewService(new FakeJobService([job]));

            var queue = await service.LoadReviewQueueAsync(workspace);

            queue.Should().ContainSingle();
            queue[0].Title.Should().Be("Chương 1: Sư nương");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadReviewQueueAsync_Should_CreateDraftForCompletedChapterWhileJobStillRunning()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateRunningMultiChapterJobWithFirstChapterCompleteAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));

            var queue = await service.LoadReviewQueueAsync(workspace);
            var firstDraftText = await service.LoadDraftTextAsync(workspace, 1);

            queue.Should().ContainSingle();
            queue[0].ChapterNumber.Should().Be(1);
            firstDraftText.Should().Be("Chapter one segment.");
            File.Exists(Path.Combine(root, "reviews", "queue", "chapter-0002.json")).Should().BeFalse();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadReviewQueueAsync_Should_RefreshTranslatedDraftFromNewerCompletedJob()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var firstJob = await CreateCompletedJobAsync(root);
            firstJob = firstJob with { UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-10) };
            var service = new FileSystemReviewService(new FakeJobService([firstJob]));
            await service.LoadReviewQueueAsync(workspace);

            var secondJob = await CreateCompletedJobAsync(root, "Refreshed translation.");
            secondJob = secondJob with { UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(10) };
            service = new FileSystemReviewService(new FakeJobService([firstJob, secondJob]));

            await service.LoadReviewQueueAsync(workspace);
            var draftText = await service.LoadDraftTextAsync(workspace, 1);
            var versions = await service.LoadVersionsAsync(workspace, 1);

            draftText.Should().Be("Refreshed translation.");
            versions.Should().Contain(version => version.Notes.Contains("Refreshed from translation job", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadReviewQueueAsync_Should_CreateDraftFromLatestCompletedJobForSameChapter()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var firstJob = await CreateCompletedJobAsync(root, "Old translation.");
            firstJob = firstJob with { UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-10) };
            var secondJob = await CreateCompletedJobAsync(root, "New translation.");
            secondJob = secondJob with { UpdatedAtUtc = DateTimeOffset.UtcNow };
            var service = new FileSystemReviewService(new FakeJobService([firstJob, secondJob]));

            await service.LoadReviewQueueAsync(workspace);
            var draftText = await service.LoadDraftTextAsync(workspace, 1);

            draftText.Should().Be("New translation.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadReviewQueueAsync_Should_NotRefreshManualReviewingDraftFromNewerCompletedJob()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var firstJob = await CreateCompletedJobAsync(root);
            firstJob = firstJob with { UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-10) };
            var service = new FileSystemReviewService(new FakeJobService([firstJob]));
            await service.LoadReviewQueueAsync(workspace);
            await service.SaveDraftTextAsync(workspace, 1, "Manual review text.");

            var secondJob = await CreateCompletedJobAsync(root, "New machine output.");
            secondJob = secondJob with { UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(10) };
            service = new FileSystemReviewService(new FakeJobService([firstJob, secondJob]));

            await service.LoadReviewQueueAsync(workspace);
            var draftText = await service.LoadDraftTextAsync(workspace, 1);

            draftText.Should().Be("Manual review text.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ApproveChapterAsync_Should_WriteFinalAndLockChapter()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));
            await service.LoadReviewQueueAsync(workspace);
            await service.SaveDraftTextAsync(workspace, 1, "Approved text.");

            var approved = await service.ApproveChapterAsync(workspace, 1);
            var editAfterApprove = async () => await service.SaveDraftTextAsync(workspace, 1, "Should fail.");

            approved.Status.Should().Be(ReviewChapterStatus.Approved);
            approved.IsApprovedLocked.Should().BeTrue();
            approved.FinalPath.Should().NotBeNull();
            File.ReadAllText(approved.FinalPath!).Should().Be("Approved text.");
            await editAfterApprove.Should().ThrowAsync<InvalidOperationException>();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ReopenChapterAsync_Should_UnlockApprovedChapterAndKeepVersion()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));
            await service.LoadReviewQueueAsync(workspace);
            await service.SaveDraftTextAsync(workspace, 1, "Approved text.");
            await service.ApproveChapterAsync(workspace, 1);

            var reopened = await service.ReopenChapterAsync(workspace, 1);
            var versions = await service.LoadVersionsAsync(workspace, 1);

            reopened.Status.Should().Be(ReviewChapterStatus.Reviewing);
            reopened.IsApprovedLocked.Should().BeFalse();
            versions.Should().Contain(version => version.VersionType == ReviewVersionType.ApprovedVersion);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RestoreVersionAsync_Should_WriteCurrentVersionAndRestoreSelectedText()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));
            await service.LoadReviewQueueAsync(workspace);
            var rawVersion = (await service.LoadVersionsAsync(workspace, 1)).Single(version => version.VersionType == ReviewVersionType.RawTranslation);
            await service.SaveDraftTextAsync(workspace, 1, "Manual change.");

            var restored = await service.RestoreVersionAsync(workspace, 1, rawVersion.Id);
            var draftText = await service.LoadDraftTextAsync(workspace, 1);
            var versions = await service.LoadVersionsAsync(workspace, 1);

            restored.Status.Should().Be(ReviewChapterStatus.Reviewing);
            draftText.Should().Be("Segment one translated.\r\n\r\nSegment two translated.");
            versions.Should().Contain(version => version.Notes.Contains("Before restoring", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task PatchWorkflow_Should_CreatePreviewApplyAndRecordHistory()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));
            await service.LoadReviewQueueAsync(workspace);

            var patch = await service.CreatePatchAsync(workspace, new ReviewPatch
            {
                ChapterNumber = 1,
                SegmentIndex = 0,
                Find = "Segment one",
                Replace = "Chapter one",
                Reason = "Better wording"
            });
            var preview = await service.PreviewPatchAsync(workspace, patch.Id);
            var applied = await service.AcceptPatchAsync(workspace, patch.Id);
            var draftText = await service.LoadDraftTextAsync(workspace, 1);
            var versions = await service.LoadVersionsAsync(workspace, 1);

            preview.CanApply.Should().BeTrue();
            preview.DiffText.Should().Contain("- Segment one");
            preview.DiffText.Should().Contain("+ Chapter one");
            applied.Status.Should().Be(ReviewPatchStatus.Applied);
            draftText.Should().Contain("Chapter one translated.");
            versions.Should().Contain(version => version.VersionType == ReviewVersionType.PatchApplied);
            File.ReadAllText(Path.Combine(root, "reviews", "patches", "history.log")).Should().Contain("applied");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RejectPatchAsync_Should_RecordRejectedPatchWithoutChangingDraft()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));
            await service.LoadReviewQueueAsync(workspace);
            var originalText = await service.LoadDraftTextAsync(workspace, 1);
            var patch = await service.CreatePatchAsync(workspace, new ReviewPatch
            {
                ChapterNumber = 1,
                Find = "Segment two",
                Replace = "Rejected change",
                Reason = "Test rejection"
            });

            var rejected = await service.RejectPatchAsync(workspace, patch.Id, "Not needed");
            var draftText = await service.LoadDraftTextAsync(workspace, 1);
            var patches = await service.LoadPatchesAsync(workspace, 1);

            rejected.Status.Should().Be(ReviewPatchStatus.Rejected);
            draftText.Should().Be(originalText);
            patches.Should().ContainSingle(existing => existing.Status == ReviewPatchStatus.Rejected);
            File.ReadAllText(Path.Combine(root, "reviews", "patches", "history.log")).Should().Contain("rejected");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task DeletePatchAsync_Should_RemovePatchFileAndRecordHistory()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));
            await service.LoadReviewQueueAsync(workspace);
            var patch = await service.CreatePatchAsync(workspace, new ReviewPatch
            {
                ChapterNumber = 1,
                Find = "Segment two",
                Replace = "Deleted change",
                Reason = "Test delete"
            });

            await service.DeletePatchAsync(workspace, patch.Id);
            var patches = await service.LoadPatchesAsync(workspace, 1);

            patches.Should().BeEmpty();
            Directory.EnumerateFiles(Path.Combine(root, "reviews", "patches", "chapter-0001"), "*.json").Should().BeEmpty();
            File.ReadAllText(Path.Combine(root, "reviews", "patches", "history.log")).Should().Contain("deleted");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteReviewChapterAsync_Should_RemoveArtifactsAndPreventAutoRecreate()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));
            await service.LoadReviewQueueAsync(workspace);
            await service.SaveDraftTextAsync(workspace, 1, "Draft to delete.");
            await service.ApproveChapterAsync(workspace, 1);

            await service.DeleteReviewChapterAsync(workspace, 1);
            var queue = await service.LoadReviewQueueAsync(workspace);

            queue.Should().BeEmpty();
            File.Exists(Path.Combine(root, "reviews", "queue", "chapter-0001.json")).Should().BeFalse();
            File.Exists(Path.Combine(root, "translations", "polished", "chapter-0001.txt")).Should().BeFalse();
            File.Exists(Path.Combine(root, "translations", "final", "chapter-0001.txt")).Should().BeFalse();
            Directory.Exists(Path.Combine(root, "reviews", "versions", "chapter-0001")).Should().BeFalse();
            File.Exists(Path.Combine(root, "reviews", "deleted", "chapter-0001.marker")).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadReviewQueueAsync_Should_RecreateDeletedChapterFromNewerJob()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var oldJob = await CreateCompletedJobAsync(root, "Old translation.");
            oldJob = oldJob with { UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-10) };
            var service = new FileSystemReviewService(new FakeJobService([oldJob]));
            await service.LoadReviewQueueAsync(workspace);
            await service.DeleteReviewChapterAsync(workspace, 1);

            var newJob = await CreateCompletedJobAsync(root, "New translation.");
            newJob = newJob with { UpdatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(10) };
            service = new FileSystemReviewService(new FakeJobService([oldJob, newJob]));

            var queue = await service.LoadReviewQueueAsync(workspace);
            var draftText = await service.LoadDraftTextAsync(workspace, 1);

            queue.Should().ContainSingle(chapter => chapter.ChapterNumber == 1);
            draftText.Should().Be("New translation.");
            File.Exists(Path.Combine(root, "reviews", "deleted", "chapter-0001.marker")).Should().BeFalse();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ClearReviewQueueAsync_Should_RemoveAllReviewArtifactsAndPreventAutoRecreate()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedMultiChapterJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));
            await service.LoadReviewQueueAsync(workspace);

            await service.ClearReviewQueueAsync(workspace);
            var queue = await service.LoadReviewQueueAsync(workspace);

            queue.Should().BeEmpty();
            Directory.Exists(Path.Combine(root, "reviews", "queue")).Should().BeFalse();
            Directory.Exists(Path.Combine(root, "reviews", "versions")).Should().BeFalse();
            Directory.Exists(Path.Combine(root, "reviews", "patches")).Should().BeFalse();
            Directory.Exists(Path.Combine(root, "translations", "polished")).Should().BeFalse();
            Directory.Exists(Path.Combine(root, "translations", "final")).Should().BeFalse();
            File.Exists(Path.Combine(root, "reviews", "deleted", "chapter-0001.marker")).Should().BeTrue();
            File.Exists(Path.Combine(root, "reviews", "deleted", "chapter-0002.marker")).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task AcceptPatchAsync_Should_NotModifyApprovedLockedChapter()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var job = await CreateCompletedJobAsync(root);
            var service = new FileSystemReviewService(new FakeJobService([job]));
            await service.LoadReviewQueueAsync(workspace);
            var patch = await service.CreatePatchAsync(workspace, new ReviewPatch
            {
                ChapterNumber = 1,
                Find = "Segment one",
                Replace = "Locked change",
                Reason = "Should fail"
            });
            await service.ApproveChapterAsync(workspace, 1);

            var applyLocked = async () => await service.AcceptPatchAsync(workspace, patch.Id);

            await applyLocked.Should().ThrowAsync<InvalidOperationException>();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task<TranslationJob> CreateCompletedJobAsync(string root, string? singleSegmentText = null)
    {
        var chapterPath = Path.Combine(root, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(chapterPath, "Source chapter.");
        var outputRoot = Path.Combine(root, "translations", "raw", "segments", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outputRoot);
        var firstOutput = Path.Combine(outputRoot, "0000.txt");
        var secondOutput = Path.Combine(outputRoot, "0001.txt");
        await File.WriteAllTextAsync(firstOutput, singleSegmentText ?? "Segment one translated.");
        if (singleSegmentText is null)
        {
            await File.WriteAllTextAsync(secondOutput, "Segment two translated.");
        }

        return new TranslationJob
        {
            Status = TranslationJobStatus.Completed,
            ChapterSourceFilePath = chapterPath,
            ProviderProfile = new ProviderProfile { ProviderId = "openai" },
            Items =
                singleSegmentText is null
                    ? [
                        new TranslationJobItem { SegmentIndex = 0, Status = TranslationJobItemStatus.Completed, OutputPath = firstOutput },
                        new TranslationJobItem { SegmentIndex = 1, Status = TranslationJobItemStatus.Completed, OutputPath = secondOutput }
                    ]
                    : [
                        new TranslationJobItem { SegmentIndex = 0, Status = TranslationJobItemStatus.Completed, OutputPath = firstOutput }
                    ]
        };
    }

    private static Task<TranslationJob> CreateCompletedMultiChapterJobAsync(string root)
    {
        var firstChapterPath = Path.Combine(root, "source", "chapters", "0001.txt");
        var secondChapterPath = Path.Combine(root, "source", "chapters", "0002.txt");
        return CreateCompletedMultiChapterJobAsync(root, firstChapterPath, secondChapterPath);
    }

    private static async Task<TranslationJob> CreateCompletedMultiChapterJobAsync(string root, string firstChapterPath, string secondChapterPath)
    {
        await File.WriteAllTextAsync(firstChapterPath, "Source chapter one.");
        await File.WriteAllTextAsync(secondChapterPath, "Source chapter two.");

        var outputRoot = Path.Combine(root, "translations", "raw", "segments", Guid.NewGuid().ToString("N"));
        var firstOutputRoot = Path.Combine(outputRoot, "chapter-0001");
        var secondOutputRoot = Path.Combine(outputRoot, "chapter-0002");
        Directory.CreateDirectory(firstOutputRoot);
        Directory.CreateDirectory(secondOutputRoot);

        var firstOutput = Path.Combine(firstOutputRoot, "0000.txt");
        var secondOutput = Path.Combine(secondOutputRoot, "0000.txt");
        await File.WriteAllTextAsync(firstOutput, "Chapter one segment.");
        await File.WriteAllTextAsync(secondOutput, "Chapter two segment.");

        return new TranslationJob
        {
            Status = TranslationJobStatus.Completed,
            ChapterSourceFilePath = firstChapterPath,
            ChapterSourceFilePaths = [firstChapterPath, secondChapterPath],
            ProviderProfile = new ProviderProfile { ProviderId = "openai" },
            Items =
            [
                new TranslationJobItem { ChapterSourceFilePath = firstChapterPath, SegmentIndex = 0, Status = TranslationJobItemStatus.Completed, OutputPath = firstOutput },
                new TranslationJobItem { ChapterSourceFilePath = secondChapterPath, SegmentIndex = 0, Status = TranslationJobItemStatus.Completed, OutputPath = secondOutput }
            ]
        };
    }

    private static async Task<TranslationJob> CreateRunningMultiChapterJobWithFirstChapterCompleteAsync(string root)
    {
        var firstChapterPath = Path.Combine(root, "source", "chapters", "0001.txt");
        var secondChapterPath = Path.Combine(root, "source", "chapters", "0002.txt");
        await File.WriteAllTextAsync(firstChapterPath, "Source chapter one.");
        await File.WriteAllTextAsync(secondChapterPath, "Source chapter two.");

        var outputRoot = Path.Combine(root, "translations", "raw", "segments", Guid.NewGuid().ToString("N"));
        var firstOutputRoot = Path.Combine(outputRoot, "chapter-0001");
        Directory.CreateDirectory(firstOutputRoot);

        var firstOutput = Path.Combine(firstOutputRoot, "0000.txt");
        await File.WriteAllTextAsync(firstOutput, "Chapter one segment.");

        return new TranslationJob
        {
            Status = TranslationJobStatus.Running,
            ChapterSourceFilePath = firstChapterPath,
            ChapterSourceFilePaths = [firstChapterPath, secondChapterPath],
            ProviderProfile = new ProviderProfile { ProviderId = "openai" },
            Items =
            [
                new TranslationJobItem { ChapterSourceFilePath = firstChapterPath, SegmentIndex = 0, Status = TranslationJobItemStatus.Completed, OutputPath = firstOutput },
                new TranslationJobItem { ChapterSourceFilePath = secondChapterPath, SegmentIndex = 0, Status = TranslationJobItemStatus.Running }
            ]
        };
    }

    private static ProjectWorkspace CreateWorkspace(string root)
    {
        return new ProjectWorkspace(root, new ProjectMetadata { Title = "Review Test" });
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Review.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "source", "chapters"));
        Directory.CreateDirectory(Path.Combine(root, "translations", "raw"));
        Directory.CreateDirectory(Path.Combine(root, "translations", "polished"));
        Directory.CreateDirectory(Path.Combine(root, "translations", "final"));
        Directory.CreateDirectory(Path.Combine(root, "reviews"));
        return root;
    }

    private sealed class FakeJobService : ITranslationJobService
    {
        private readonly IReadOnlyList<TranslationJob> _jobs;

        public FakeJobService(IReadOnlyList<TranslationJob> jobs)
        {
            _jobs = jobs;
        }

        public Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, PromptProfile promptProfile, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, JobExecutionOptions executionOptions, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, IReadOnlyList<string> chapterSourceFilePaths, ProviderProfile providerProfile, PromptProfile promptProfile, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, IReadOnlyList<string> chapterSourceFilePaths, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, IReadOnlyList<string> chapterSourceFilePaths, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, JobExecutionOptions executionOptions, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<TranslationJob?> LoadJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_jobs.FirstOrDefault(job => job.Id == jobId));
        }

        public Task<IReadOnlyList<TranslationJob>> LoadJobsAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_jobs);
        }

        public Task<TranslationJob> RunJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<TranslationJob> PauseJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<TranslationJob> ResumeJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<TranslationJob> CancelJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task DeleteJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }
}
