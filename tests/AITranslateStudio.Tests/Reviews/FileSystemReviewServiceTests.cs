using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Jobs;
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

    private static async Task<TranslationJob> CreateCompletedJobAsync(string root)
    {
        var chapterPath = Path.Combine(root, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(chapterPath, "Source chapter.");
        var outputRoot = Path.Combine(root, "translations", "raw", "segments", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outputRoot);
        var firstOutput = Path.Combine(outputRoot, "0000.txt");
        var secondOutput = Path.Combine(outputRoot, "0001.txt");
        await File.WriteAllTextAsync(firstOutput, "Segment one translated.");
        await File.WriteAllTextAsync(secondOutput, "Segment two translated.");

        return new TranslationJob
        {
            Status = TranslationJobStatus.Completed,
            ChapterSourceFilePath = chapterPath,
            ProviderProfile = new ProviderProfile { ProviderId = "mock.ai" },
            Items =
            [
                new TranslationJobItem { SegmentIndex = 0, Status = TranslationJobItemStatus.Completed, OutputPath = firstOutput },
                new TranslationJobItem { SegmentIndex = 1, Status = TranslationJobItemStatus.Completed, OutputPath = secondOutput }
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

        public Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, CancellationToken cancellationToken = default)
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
    }
}
