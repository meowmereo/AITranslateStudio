using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Application.Translation;
using AITranslateStudio.Core.Glossary;
using AITranslateStudio.Core.Jobs;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Infrastructure.Jobs;
using AITranslateStudio.Infrastructure.PreTranslation;
using AITranslateStudio.Infrastructure.Segments;
using FluentAssertions;
using Newtonsoft.Json;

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

            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile(), CreatePromptProfile());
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
    public async Task CreateTranslateJobAsync_Should_CreateMissingSegmentPlanAutomatically()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateChapterAsync(workspace);
            var service = CreateService();
            var segmentSettings = new SegmentSettings { TargetTokens = 4, MaximumTokens = 8, IncludeOverlapContext = true, OverlapTokenLimit = 2 };
            var executionOptions = new JobExecutionOptions
            {
                TimeoutSeconds = 45,
                RetryCount = 4,
                EnableApiRateLimit = true,
                RequestsPerMinute = 60,
                TokensPerMinute = 100000,
                RequestsPerDay = 1000
            };

            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile(), CreatePromptProfile(), segmentSettings, executionOptions);
            var generatedPlan = await new FileSystemSegmentService().LoadPlanAsync(workspace, chapterPath);

            job.Status.Should().Be(TranslationJobStatus.Pending);
            job.Items.Should().NotBeEmpty();
            job.ExecutionOptions.Should().Be(executionOptions);
            job.SegmentTargetTokens.Should().Be(segmentSettings.TargetTokens);
            job.SegmentMaximumTokens.Should().Be(segmentSettings.MaximumTokens);
            job.SegmentIncludeOverlapContext.Should().Be(segmentSettings.IncludeOverlapContext);
            job.SegmentOverlapTokenLimit.Should().Be(segmentSettings.OverlapTokenLimit);
            generatedPlan.Should().NotBeNull();
            generatedPlan!.Segments.Should().HaveCount(job.Items.Count);
            generatedPlan.Settings.Should().Be(segmentSettings);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CreateTranslateJobAsync_Should_DisableApiRateLimitWhenNoLimitsAreConfigured()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateChapterAsync(workspace);
            var service = CreateService();

            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings(),
                new JobExecutionOptions { EnableApiRateLimit = true });

            job.ExecutionOptions.EnableApiRateLimit.Should().BeFalse();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CreateTranslateJobAsync_Should_CreateSingleJobForMultipleChapters()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var firstChapterPath = await CreateSegmentPlanAsync(workspace, "0001.txt");
            var secondChapterPath = await CreateSegmentPlanAsync(workspace, "0002.txt");
            var service = CreateService();

            var job = await service.CreateTranslateJobAsync(workspace, [firstChapterPath, secondChapterPath], CreateProviderProfile(), CreatePromptProfile());
            var loadedJob = await service.LoadJobAsync(workspace, job.Id);
            var completedJob = await service.RunJobAsync(workspace, job.Id);

            job.ChapterCount.Should().Be(2);
            loadedJob.Should().NotBeNull();
            loadedJob!.ChapterSourceFilePaths.Should().BeEquivalentTo([firstChapterPath, secondChapterPath]);
            job.ChapterSourceFilePaths.Should().BeEquivalentTo([firstChapterPath, secondChapterPath]);
            job.Items.Should().Contain(item => item.ChapterSourceFilePath == firstChapterPath);
            job.Items.Should().Contain(item => item.ChapterSourceFilePath == secondChapterPath);
            completedJob.Status.Should().Be(TranslationJobStatus.Completed);
            completedJob.Items.Should().OnlyContain(item => !string.IsNullOrWhiteSpace(item.OutputPath) && File.Exists(item.OutputPath));
            completedJob.Items.Where(item => item.ChapterSourceFilePath == firstChapterPath)
                .Should().OnlyContain(item => item.OutputPath!.Contains("chapter-0001", StringComparison.OrdinalIgnoreCase));
            completedJob.Items.Where(item => item.ChapterSourceFilePath == secondChapterPath)
                .Should().OnlyContain(item => item.OutputPath!.Contains("chapter-0002", StringComparison.OrdinalIgnoreCase));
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
            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile(), CreatePromptProfile());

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
    public async Task RunJobAsync_Should_TranslateChapterTitleWhenEnabled()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = Path.Combine(workspace.RootPath, "source", "chapters", "0001.txt");
            await File.WriteAllTextAsync(chapterPath, "第1章 师娘\n\nBody text with enough words.");
            var segmentService = new FileSystemSegmentService();
            await segmentService.CreatePlanAsync(workspace, chapterPath, new SegmentSettings { TargetTokens = 20, MaximumTokens = 40 });
            var pipeline = new TitleAwareTranslationPipeline();
            var service = CreateService(pipeline);
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings { TargetTokens = 20, MaximumTokens = 40 },
                new JobExecutionOptions
                {
                    EnableTranslatedChapterTitle = true,
                    ChapterTitlePrompt = "Return Chương {number}: title"
                });

            var completedJob = await service.RunJobAsync(workspace, job.Id);

            completedJob.TranslatedChapterTitles.Should().ContainKey(chapterPath)
                .WhoseValue.Should().Be("Chương 1: Sư nương");
            pipeline.TitlePrompt.Should().Contain("Current chapter number: 1");
            pipeline.TitlePrompt.Should().Contain("Raw source title: 第1章 师娘");
            pipeline.TitlePrompt.Should().Contain("Previous translated title: (none)");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }


    [Fact]
    public async Task RunJobAsync_Should_GenerateItemsForLegacyJobWithoutSegmentItems()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateChapterAsync(workspace);
            var service = CreateService();
            var segmentSettings = new SegmentSettings { TargetTokens = 4, MaximumTokens = 9, IncludeOverlapContext = true, OverlapTokenLimit = 3 };
            var job = new TranslationJob
            {
                Status = TranslationJobStatus.Pending,
                ChapterSourceFilePath = chapterPath,
                ChapterSourceFilePaths = [chapterPath],
                ProviderProfile = CreateProviderProfile(),
                PromptProfile = CreatePromptProfile(),
                SegmentTargetTokens = segmentSettings.TargetTokens,
                SegmentMaximumTokens = segmentSettings.MaximumTokens,
                SegmentIncludeOverlapContext = segmentSettings.IncludeOverlapContext,
                SegmentOverlapTokenLimit = segmentSettings.OverlapTokenLimit,
                Items = []
            };
            await WriteJobAsync(root, job);

            var completedJob = await service.RunJobAsync(workspace, job.Id);
            var generatedPlan = await new FileSystemSegmentService().LoadPlanAsync(workspace, chapterPath);

            completedJob.Status.Should().Be(TranslationJobStatus.Completed);
            completedJob.Items.Should().NotBeEmpty();
            completedJob.CompletedSegments.Should().Be(completedJob.TotalSegments);
            generatedPlan.Should().NotBeNull();
            generatedPlan!.Settings.Should().Be(segmentSettings);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RunJobAsync_Should_PreConvertGlossaryRawTextToTagsAndRestoreTargetText()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var glossaryStore = new FileSystemCustomGlossaryStore();
            var glossary = await glossaryStore.SaveAsync(workspace, new CustomGlossary
            {
                Name = "Main Glossy",
                Entries =
                [
                    new CustomGlossaryEntry
                    {
                        RawText = "First paragraph",
                        TargetText = "Đoạn đầu",
                        Tag = "mainchar1"
                    }
                ]
            });
            var service = CreateService(customGlossaryStore: glossaryStore);
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings { TargetTokens = 6, MaximumTokens = 20 },
                new JobExecutionOptions
                {
                    EnablePreTranslationGlossary = true,
                    PreTranslationGlossaryId = glossary.Id,
                    PreTranslationGlossaryName = glossary.Name,
                    ReplaceGlossaryRawWithTags = true,
                    RestoreGlossaryTagsAfterTranslation = true
                });

            var completedJob = await service.RunJobAsync(workspace, job.Id);
            var firstOutput = await File.ReadAllTextAsync(completedJob.Items.First().OutputPath!);

            firstOutput.Should().Contain("Đoạn đầu");
            firstOutput.Should().NotContain("<mainchar1>");
            firstOutput.Should().NotContain("First paragraph");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RunJobAsync_Should_PreConvertOnlySelectedGlossaryEntriesWhenConfigured()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var glossaryStore = new FileSystemCustomGlossaryStore();
            var selectedEntry = new CustomGlossaryEntry
            {
                RawText = "First paragraph",
                TargetText = "Đoạn đầu",
                Tag = "first"
            };
            var ignoredEntry = new CustomGlossaryEntry
            {
                RawText = "Second paragraph",
                TargetText = "Đoạn sau",
                Tag = "second"
            };
            var glossary = await glossaryStore.SaveAsync(workspace, new CustomGlossary
            {
                Name = "Main Glossy",
                Entries = [selectedEntry, ignoredEntry]
            });
            var service = CreateService(customGlossaryStore: glossaryStore);
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings { TargetTokens = 6, MaximumTokens = 20 },
                new JobExecutionOptions
                {
                    EnablePreTranslationGlossary = true,
                    PreTranslationGlossaryId = glossary.Id,
                    PreTranslationGlossaryName = glossary.Name,
                    UseSelectedPreTranslationGlossaryEntriesOnly = true,
                    SelectedPreTranslationGlossaryEntryIds = [selectedEntry.Id],
                    ReplaceGlossaryRawWithTags = true,
                    RestoreGlossaryTagsAfterTranslation = true
                });

            var completedJob = await service.RunJobAsync(workspace, job.Id);
            var outputText = string.Join("\n", await Task.WhenAll(completedJob.Items.Select(item => File.ReadAllTextAsync(item.OutputPath!))));

            outputText.Should().Contain("Đoạn đầu");
            outputText.Should().Contain("Second paragraph");
            outputText.Should().NotContain("Đoạn sau");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RunJobAsync_Should_UseGlossarySnapshotCreatedWithJob()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var glossaryStore = new FileSystemCustomGlossaryStore();
            var glossary = await glossaryStore.SaveAsync(workspace, new CustomGlossary
            {
                Name = "Main Glossy",
                Entries =
                [
                    new CustomGlossaryEntry
                    {
                        RawText = "First paragraph",
                        TargetText = "Snapshot Value",
                        Tag = "first"
                    }
                ]
            });
            var service = CreateService(customGlossaryStore: glossaryStore);
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings { TargetTokens = 6, MaximumTokens = 20 },
                new JobExecutionOptions
                {
                    EnablePreTranslationGlossary = true,
                    PreTranslationGlossaryId = glossary.Id,
                    PreTranslationGlossaryName = glossary.Name,
                    ReplaceGlossaryRawWithTags = true,
                    RestoreGlossaryTagsAfterTranslation = true
                });

            await glossaryStore.SaveAsync(workspace, glossary with
            {
                Entries =
                [
                    glossary.Entries[0] with { TargetText = "Live Value Changed Later" }
                ]
            });

            var completedJob = await service.RunJobAsync(workspace, job.Id);
            var outputText = string.Join("\n", await Task.WhenAll(completedJob.Items.Select(item => File.ReadAllTextAsync(item.OutputPath!))));
            var snapshotPath = Path.Combine(root, "work", "jobs", job.Id.ToString("N"), "glossary-snapshot.json");
            var reportPath = Path.Combine(root, "work", "jobs", job.Id.ToString("N"), "glossary-apply-report.jsonl");

            job.GlossarySnapshotPath.Should().Be(snapshotPath);
            job.GlossarySnapshotEntryCount.Should().Be(1);
            File.Exists(snapshotPath).Should().BeTrue();
            File.Exists(reportPath).Should().BeTrue();
            outputText.Should().Contain("Snapshot Value");
            outputText.Should().NotContain("Live Value Changed Later");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RunJobAsync_Should_WriteGlossaryReportOnlyForSuccessfulAttempt()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var glossaryStore = new FileSystemCustomGlossaryStore();
            var glossary = await glossaryStore.SaveAsync(workspace, new CustomGlossary
            {
                Name = "Main Glossy",
                Entries =
                [
                    new CustomGlossaryEntry
                    {
                        RawText = "First paragraph",
                        TargetText = "Đoạn đầu",
                        Tag = "first"
                    }
                ]
            });
            var service = CreateService(new FailOncePipeline(), glossaryStore);
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings { TargetTokens = 6, MaximumTokens = 20 },
                new JobExecutionOptions
                {
                    RetryCount = 2,
                    EnablePreTranslationGlossary = true,
                    PreTranslationGlossaryId = glossary.Id,
                    PreTranslationGlossaryName = glossary.Name,
                    ReplaceGlossaryRawWithTags = true,
                    RestoreGlossaryTagsAfterTranslation = true
                });

            var completedJob = await service.RunJobAsync(workspace, job.Id);
            var reportPath = Path.Combine(root, "work", "jobs", job.Id.ToString("N"), "glossary-apply-report.jsonl");
            var reportLines = await File.ReadAllLinesAsync(reportPath);

            completedJob.Status.Should().Be(TranslationJobStatus.Completed);
            reportLines.Should().ContainSingle();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RunJobAsync_Should_ReportMissingGlossaryTargetWhenProviderDropsToken()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var glossaryStore = new FileSystemCustomGlossaryStore();
            var glossary = await glossaryStore.SaveAsync(workspace, new CustomGlossary
            {
                Name = "Main Glossy",
                Entries =
                [
                    new CustomGlossaryEntry
                    {
                        RawText = "First paragraph",
                        TargetText = "Đoạn đầu",
                        Tag = "first"
                    }
                ]
            });
            var service = CreateService(new DroppedTokenPipeline(), glossaryStore);
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings { TargetTokens = 6, MaximumTokens = 20 },
                new JobExecutionOptions
                {
                    EnablePreTranslationGlossary = true,
                    PreTranslationGlossaryId = glossary.Id,
                    PreTranslationGlossaryName = glossary.Name,
                    ReplaceGlossaryRawWithTags = true,
                    RestoreGlossaryTagsAfterTranslation = true
                });

            var completedJob = await service.RunJobAsync(workspace, job.Id);
            var reportPath = Path.Combine(root, "work", "jobs", job.Id.ToString("N"), "glossary-apply-report.jsonl");
            var report = JsonConvert.DeserializeObject<GlossaryApplyReport>((await File.ReadAllLinesAsync(reportPath)).Single());

            completedJob.Status.Should().Be(TranslationJobStatus.Completed);
            report.Should().NotBeNull();
            report!.MissingTargetTexts.Should().ContainSingle("Đoạn đầu");
            report.UnrestoredTokens.Should().BeEmpty();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RunJobAsync_Should_NotReportMissingGlossaryTargetWhenRestoreIsDisabled()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var glossaryStore = new FileSystemCustomGlossaryStore();
            var glossary = await glossaryStore.SaveAsync(workspace, new CustomGlossary
            {
                Name = "Main Glossy",
                Entries =
                [
                    new CustomGlossaryEntry
                    {
                        RawText = "First paragraph",
                        TargetText = "Đoạn đầu",
                        Tag = "first"
                    }
                ]
            });
            var service = CreateService(new DroppedTokenPipeline(), glossaryStore);
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings { TargetTokens = 6, MaximumTokens = 20 },
                new JobExecutionOptions
                {
                    EnablePreTranslationGlossary = true,
                    PreTranslationGlossaryId = glossary.Id,
                    PreTranslationGlossaryName = glossary.Name,
                    ReplaceGlossaryRawWithTags = true,
                    RestoreGlossaryTagsAfterTranslation = false
                });

            var completedJob = await service.RunJobAsync(workspace, job.Id);
            var reportPath = Path.Combine(root, "work", "jobs", job.Id.ToString("N"), "glossary-apply-report.jsonl");
            var report = JsonConvert.DeserializeObject<GlossaryApplyReport>((await File.ReadAllLinesAsync(reportPath)).Single());

            completedJob.Status.Should().Be(TranslationJobStatus.Completed);
            report.Should().NotBeNull();
            report!.MissingTargetTexts.Should().BeEmpty();
            report.UnrestoredTokens.Should().BeEmpty();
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
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings(),
                new JobExecutionOptions { RetryCount = 1 });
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
    public async Task RunJobAsync_Should_RetryFailedSegmentsWhenRunAgain()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var pipeline = new FailOncePipeline();
            var service = CreateService(pipeline);
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings(),
                new JobExecutionOptions { RetryCount = 1 });
            var failedJob = await service.RunJobAsync(workspace, job.Id);

            failedJob.Status.Should().Be(TranslationJobStatus.Failed);

            var rerunJob = await service.RunJobAsync(workspace, job.Id);

            rerunJob.Status.Should().Be(TranslationJobStatus.Completed);
            rerunJob.FailedSegments.Should().Be(0);
            rerunJob.CompletedSegments.Should().Be(rerunJob.TotalSegments);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RunJobAsync_Should_RetryFailedSegmentsWhenPriorRetryCountExceededOldHiddenLimit()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var pipeline = new FailFirstCallsPipeline(20);
            var service = CreateService(pipeline);
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings(),
                new JobExecutionOptions { RetryCount = 20 });
            var failedJob = await service.RunJobAsync(workspace, job.Id);

            failedJob.Status.Should().Be(TranslationJobStatus.Failed);
            failedJob.Items.Should().Contain(item => item.Status == TranslationJobItemStatus.Failed && item.RetryCount == 20);

            var rerunJob = await service.RunJobAsync(workspace, job.Id);

            rerunJob.Status.Should().Be(TranslationJobStatus.Completed);
            rerunJob.FailedSegments.Should().Be(0);
            rerunJob.CompletedSegments.Should().Be(rerunJob.TotalSegments);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ResumeJobAsync_Should_RecoverStaleRunningJob()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var pipeline = new FailOncePipeline();
            var service = CreateService(pipeline);
            var job = await service.CreateTranslateJobAsync(
                workspace,
                chapterPath,
                CreateProviderProfile(),
                CreatePromptProfile(),
                new SegmentSettings(),
                new JobExecutionOptions { RetryCount = 1 });
            var failedJob = await service.RunJobAsync(workspace, job.Id);
            await WriteJobAsync(root, failedJob with { Status = TranslationJobStatus.Running });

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
    public async Task RunJobAsync_Should_NotTranslateCompletedSegmentsAgain()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var pipeline = new CountingTranslationPipeline();
            var service = CreateService(pipeline);
            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile(), CreatePromptProfile());
            var completedJob = await service.RunJobAsync(workspace, job.Id);
            var firstRunCount = pipeline.CallCount;

            var rerunJob = await service.RunJobAsync(workspace, completedJob.Id);

            rerunJob.Status.Should().Be(TranslationJobStatus.Completed);
            pipeline.CallCount.Should().Be(firstRunCount);
            completedJob.Items.Select(item => item.OutputPath).Should().BeEquivalentTo(rerunJob.Items.Select(item => item.OutputPath));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RunJobAsync_Should_RegenerateCompletedSegmentsWhenOutputFileIsMissing()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var pipeline = new CountingTranslationPipeline();
            var service = CreateService(pipeline);
            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile(), CreatePromptProfile());
            var completedJob = await service.RunJobAsync(workspace, job.Id);
            var missingOutputPath = completedJob.Items[0].OutputPath!;
            File.Delete(missingOutputPath);
            var firstRunCount = pipeline.CallCount;

            var rerunJob = await service.RunJobAsync(workspace, completedJob.Id);

            rerunJob.Status.Should().Be(TranslationJobStatus.Completed);
            pipeline.CallCount.Should().Be(firstRunCount + 1);
            rerunJob.Items.Should().OnlyContain(item => File.Exists(item.OutputPath));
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
            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile(), CreatePromptProfile());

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
            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile(), CreatePromptProfile());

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

    [Fact]
    public async Task DeleteJobAsync_Should_RemoveJobMetadataAndGeneratedSegmentOutput()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapterPath = await CreateSegmentPlanAsync(workspace);
            var service = CreateService();
            var job = await service.CreateTranslateJobAsync(workspace, chapterPath, CreateProviderProfile(), CreatePromptProfile());
            var completedJob = await service.RunJobAsync(workspace, job.Id);
            var outputRoot = Path.Combine(root, "translations", "raw", "segments", job.Id.ToString("N"));

            completedJob.Items.Should().OnlyContain(item => File.Exists(item.OutputPath));
            await service.DeleteJobAsync(workspace, job.Id);
            var loadedJob = await service.LoadJobAsync(workspace, job.Id);

            loadedJob.Should().BeNull();
            File.Exists(Path.Combine(root, "work", "jobs", $"{job.Id:N}.json")).Should().BeFalse();
            Directory.Exists(outputRoot).Should().BeFalse();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task<string> CreateSegmentPlanAsync(ProjectWorkspace workspace, string fileName = "0001.txt")
    {
        var chapterPath = await CreateChapterAsync(workspace, fileName);
        var segmentService = new FileSystemSegmentService();
        await segmentService.CreatePlanAsync(workspace, chapterPath, new SegmentSettings { TargetTokens = 6, MaximumTokens = 20 });
        return chapterPath;
    }

    private static async Task<string> CreateChapterAsync(ProjectWorkspace workspace, string fileName = "0001.txt")
    {
        var chapterPath = Path.Combine(workspace.RootPath, "source", "chapters", fileName);
        await File.WriteAllTextAsync(chapterPath, "First paragraph has enough text.\n\nSecond paragraph has enough text.");
        return chapterPath;
    }

    private static async Task WriteJobAsync(string root, TranslationJob job)
    {
        var jobPath = Path.Combine(root, "work", "jobs", $"{job.Id:N}.json");
        Directory.CreateDirectory(Path.GetDirectoryName(jobPath)!);
        await File.WriteAllTextAsync(jobPath, JsonConvert.SerializeObject(job));
    }

    private static ITranslationJobService CreateService(ITranslationPipeline? pipeline = null, FileSystemCustomGlossaryStore? customGlossaryStore = null)
    {
        return new FileSystemTranslationJobService(
            new FileSystemSegmentService(),
            pipeline ?? new EchoTranslationPipeline(),
            customGlossaryStore ?? new FileSystemCustomGlossaryStore());
    }

    private static ProviderProfile CreateProviderProfile()
    {
        return new ProviderProfile
        {
            Name = "OpenAI Compatible",
            ProviderId = "openai",
            Category = ProviderCategory.Ai,
            ModelId = "test-model"
        };
    }

    private static PromptProfile CreatePromptProfile()
    {
        return new PromptProfile
        {
            Name = "Test Prompt",
            StylePrompt = "Use test style."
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
                TranslatedText = "[translated] " + request.SourceText,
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

    private sealed class DroppedTokenPipeline : ITranslationPipeline
    {
        public Task<TranslationPipelineResult> TranslateSegmentAsync(TranslationPipelineRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new TranslationPipelineResult
            {
                TranslatedText = "Provider returned text without the protected glossary token.",
                Attempts = 1
            });
        }
    }

    private sealed class FailFirstCallsPipeline : ITranslationPipeline
    {
        private readonly int _failCallCount;
        private int _callCount;

        public FailFirstCallsPipeline(int failCallCount)
        {
            _failCallCount = failCallCount;
        }

        public Task<TranslationPipelineResult> TranslateSegmentAsync(TranslationPipelineRequest request, CancellationToken cancellationToken = default)
        {
            _callCount++;
            if (_callCount <= _failCallCount)
            {
                throw new InvalidOperationException("temporary failure");
            }

            return Task.FromResult(new TranslationPipelineResult
            {
                TranslatedText = "[retry-ok] " + request.SourceText
            });
        }
    }

    private sealed class CountingTranslationPipeline : ITranslationPipeline
    {
        public int CallCount { get; private set; }

        public Task<TranslationPipelineResult> TranslateSegmentAsync(TranslationPipelineRequest request, CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(new TranslationPipelineResult
            {
                TranslatedText = $"[call-{CallCount}] {request.SourceText}"
            });
        }
    }

    private sealed class TitleAwareTranslationPipeline : ITranslationPipeline
    {
        public string TitlePrompt { get; private set; } = string.Empty;

        public Task<TranslationPipelineResult> TranslateSegmentAsync(TranslationPipelineRequest request, CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrWhiteSpace(request.PromptOverride))
            {
                TitlePrompt = request.PromptOverride;
                return Task.FromResult(new TranslationPipelineResult
                {
                    TranslatedText = "Chương 1: Sư nương"
                });
            }

            return Task.FromResult(new TranslationPipelineResult
            {
                TranslatedText = "[translated] " + request.SourceText
            });
        }
    }
}
