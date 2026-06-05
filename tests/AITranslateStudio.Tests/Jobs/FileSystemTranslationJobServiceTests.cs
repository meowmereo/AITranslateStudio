using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Application.Translation;
using AITranslateStudio.Core.Jobs;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Infrastructure.Jobs;
using AITranslateStudio.Infrastructure.Segments;
using AITranslateStudio.Providers.Mock;
using FluentAssertions;

namespace AITranslateStudio.Tests.Jobs;

public sealed class FileSystemTranslationJobServiceTests
{
    [Fact]
    public async Task CreateTranslateJobAsync_Should_CreateAndPersistJobFromSegmentPlan()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var service = CreateService();

            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile());
            var loadedJob = await service.LoadJobAsync(workspace, job.Id);

            job.Status.Should().Be(TranslationJobStatus.Pending);
            job.Items.Should().NotBeEmpty();
            loadedJob.Should().NotBeNull();
            File.Exists(Path.Combine(root, "work", "jobs", $"{job.Id:N}.json")).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RunJobAsync_Should_RunSequentiallyAndPersistProgress()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var service = CreateService();
            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile());

            var completedJob = await service.RunJobAsync(workspace, job.Id);

            completedJob.Status.Should().Be(TranslationJobStatus.Completed);
            completedJob.CompletedSegments.Should().Be(completedJob.TotalSegments);
            completedJob.Items.Should().OnlyContain(item => !string.IsNullOrWhiteSpace(item.OutputPath));
            completedJob.Items.Select(item => item.OutputPath!).Should().OnlyContain(path => File.Exists(path));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ResumeJobAsync_Should_RetryFailedSegments()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var pipeline = new FailOncePipeline();
            var service = CreateService(pipeline);
            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile());
            var failedJob = await service.RunJobAsync(workspace, job.Id);

            failedJob.Status.Should().Be(TranslationJobStatus.Failed);

            var resumedJob = await service.ResumeJobAsync(workspace, job.Id);

            resumedJob.Status.Should().Be(TranslationJobStatus.Completed);
            resumedJob.FailedSegments.Should().Be(0);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadJobsAsync_Should_LoadPersistedJobHistory()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var service = CreateService();
            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile());

            var jobs = await service.LoadJobsAsync(workspace);

            jobs.Should().ContainSingle(loadedJob => loadedJob.Id == job.Id);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CancelJobAsync_Should_PersistCancelledStatus()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var service = CreateService();
            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile());

            var cancelledJob = await service.CancelJobAsync(workspace, job.Id);
            var loadedJob = await service.LoadJobAsync(workspace, job.Id);

            cancelledJob.Status.Should().Be(TranslationJobStatus.Cancelled);
            loadedJob!.Status.Should().Be(TranslationJobStatus.Cancelled);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task<string> CreateSegmentPlanAsync(ProjectWorkspace workspace)
    {
        var chapterPath = Path.Combine(workspace.RootPath, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(chapterPath, "First paragraph has enough text.\n\nSecond paragraph has enough text.");
        var segmentService = new FileSystemSegmentService();
        await segmentService.CreatePlanAsync(workspace, chapterPath, new SegmentSettings { TargetTokens = 6, MaximumTokens = 20 });
        return chapterPath;
    }

    private static ITranslationJobService CreateService(ITranslationPipeline? pipeline = null)
    {
        return new FileSystemTranslationJobService(
            new FileSystemSegmentService(),
            pipeline ?? new EchoTranslationPipeline());
    }

    private static ProviderProfile CreateProviderProfile()
    {
        return new ProviderProfile
        {
            Name = "Mock AI",
            ProviderId = MockAiTranslationProvider.Id,
            Category = ProviderCategory.Ai,
            ModelId = "mock-model"
        };
    }

    private static ProjectWorkspace CreateWorkspace(string root)
    {
        return new ProjectWorkspace(root, new ProjectMetadata { Title = "Job Test" });
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Jobs.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "source", "chapters"));
        Directory.CreateDirectory(Path.Combine(root, "work", "segments"));
        Directory.CreateDirectory(Path.Combine(root, "translations", "raw"));
        Directory.CreateDirectory(Path.Combine(root, "logs"));
        return root;
    }

    private sealed class EchoTranslationPipeline : ITranslationPipeline
    {
        public Task<TranslationPipelineResult> TranslateSegmentAsync(TranslationPipelineRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new TranslationPipelineResult
            {
                TranslatedText = "[mock] " + request.SourceText,
                Attempts = 1
            });
        }
    }

    private sealed class FailOncePipeline : ITranslationPipeline
    {
        private bool _hasFailed;

        public Task<TranslationPipelineResult> TranslateSegmentAsync(TranslationPipelineRequest request, CancellationToken cancellationToken = default)
        {
            if (!_hasFailed)
            {
                _hasFailed = true;
                throw new InvalidOperationException("temporary failure");
            }

            return Task.FromResult(new TranslationPipelineResult
            {
                TranslatedText = "[retry-ok] " + request.SourceText
            });
        }
    }
}
