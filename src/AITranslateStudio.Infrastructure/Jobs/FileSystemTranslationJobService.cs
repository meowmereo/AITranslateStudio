using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.Diagnostics;
using AITranslateStudio.Application.PreTranslation;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Application.Translation;
using AITranslateStudio.Core.Glossary;
using AITranslateStudio.Core.Jobs;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Providers;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Text;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.Jobs;

public sealed partial class FileSystemTranslationJobService : ITranslationJobService
{
    private static readonly SegmentSettings DefaultTranslationSegmentSettings = new();
    private static readonly JobExecutionOptions DefaultExecutionOptions = new();

    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Formatting = Formatting.Indented,
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    private readonly ISegmentService _segmentService;
    private readonly ITranslationPipeline _translationPipeline;
    private readonly ICustomGlossaryStore _customGlossaryStore;
    private readonly IGlossaryApplyService _glossaryApplyService;
    private readonly IJobDebugLogSink _debugLog;

    public FileSystemTranslationJobService(
        ISegmentService segmentService,
        ITranslationPipeline translationPipeline,
        ICustomGlossaryStore customGlossaryStore,
        IGlossaryApplyService? glossaryApplyService = null,
        IJobDebugLogSink? debugLog = null)
    {
        _segmentService = segmentService;
        _translationPipeline = translationPipeline;
        _customGlossaryStore = customGlossaryStore;
        _glossaryApplyService = glossaryApplyService ?? new GlossaryApplyService();
        _debugLog = debugLog ?? new JobDebugLogSink();
    }

    public async Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, PromptProfile promptProfile, CancellationToken cancellationToken = default)
    {
        return await CreateTranslateJobAsync(workspace, [chapterSourceFilePath], providerProfile, promptProfile, DefaultTranslationSegmentSettings, DefaultExecutionOptions, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, CancellationToken cancellationToken = default)
    {
        return await CreateTranslateJobAsync(workspace, [chapterSourceFilePath], providerProfile, promptProfile, segmentSettings, DefaultExecutionOptions, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, JobExecutionOptions executionOptions, CancellationToken cancellationToken = default)
    {
        return await CreateTranslateJobAsync(workspace, [chapterSourceFilePath], providerProfile, promptProfile, segmentSettings, executionOptions, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, IReadOnlyList<string> chapterSourceFilePaths, ProviderProfile providerProfile, PromptProfile promptProfile, CancellationToken cancellationToken = default)
    {
        return await CreateTranslateJobAsync(workspace, chapterSourceFilePaths, providerProfile, promptProfile, DefaultTranslationSegmentSettings, DefaultExecutionOptions, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, IReadOnlyList<string> chapterSourceFilePaths, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, CancellationToken cancellationToken = default)
    {
        return await CreateTranslateJobAsync(workspace, chapterSourceFilePaths, providerProfile, promptProfile, segmentSettings, DefaultExecutionOptions, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, IReadOnlyList<string> chapterSourceFilePaths, ProviderProfile providerProfile, PromptProfile promptProfile, SegmentSettings segmentSettings, JobExecutionOptions executionOptions, CancellationToken cancellationToken = default)
    {
        if (chapterSourceFilePaths.Count == 0)
        {
            throw new InvalidOperationException("Select at least one chapter before creating a translate job.");
        }

        var distinctChapterPaths = chapterSourceFilePaths
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (distinctChapterPaths.Count == 0)
        {
            throw new InvalidOperationException("Select at least one chapter before creating a translate job.");
        }

        var items = new List<TranslationJobItem>();
        foreach (var chapterPath in distinctChapterPaths)
        {
            var segmentPlan = await EnsureSegmentPlanAsync(workspace, chapterPath, segmentSettings, cancellationToken).ConfigureAwait(false);

            items.AddRange(segmentPlan.Segments.Select(segment => new TranslationJobItem
            {
                ChapterSourceFilePath = chapterPath,
                SegmentIndex = segment.SegmentIndex,
                SourceText = segment.SourceText
            }));
        }

        var normalizedExecutionOptions = NormalizeExecutionOptions(executionOptions);
        var job = new TranslationJob
        {
            JobType = TranslationJobType.Translate,
            Status = TranslationJobStatus.Pending,
            ChapterSourceFilePath = distinctChapterPaths[0],
            ChapterSourceFilePaths = distinctChapterPaths,
            ProviderProfile = providerProfile,
            PromptProfile = promptProfile,
            ExecutionOptions = normalizedExecutionOptions,
            SegmentTargetTokens = segmentSettings.TargetTokens,
            SegmentMaximumTokens = segmentSettings.MaximumTokens,
            SegmentIncludeOverlapContext = segmentSettings.IncludeOverlapContext,
            SegmentOverlapTokenLimit = segmentSettings.OverlapTokenLimit,
            Items = items
        };

        job = await CreateGlossarySnapshotAsync(workspace, job, normalizedExecutionOptions, cancellationToken).ConfigureAwait(false);
        await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
        return job;
    }

    private async Task<SegmentPlan> EnsureSegmentPlanAsync(ProjectWorkspace workspace, string chapterPath, SegmentSettings segmentSettings, CancellationToken cancellationToken)
    {
        var currentPlan = await _segmentService.LoadPlanAsync(workspace, chapterPath, cancellationToken).ConfigureAwait(false);
        if (currentPlan is not null && currentPlan.Settings == segmentSettings)
        {
            return currentPlan;
        }

        return await _segmentService.CreatePlanAsync(workspace, chapterPath, segmentSettings, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TranslationJob?> LoadJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
    {
        var jobPath = GetJobPath(workspace, jobId);

        if (!File.Exists(jobPath))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(jobPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        return JsonConvert.DeserializeObject<TranslationJob>(json, JsonSettings);
    }

    public async Task<IReadOnlyList<TranslationJob>> LoadJobsAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        var jobsRoot = Path.Combine(workspace.RootPath, "work", "jobs");

        if (!Directory.Exists(jobsRoot))
        {
            return [];
        }

        var jobs = new List<TranslationJob>();

        foreach (var jobPath in Directory.EnumerateFiles(jobsRoot, "*.json").OrderByDescending(File.GetLastWriteTimeUtc))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var json = await File.ReadAllTextAsync(jobPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            var job = JsonConvert.DeserializeObject<TranslationJob>(json, JsonSettings);

            if (job is not null)
            {
                jobs.Add(job);
            }
        }

        return jobs;
    }

    public async Task<TranslationJob> RunJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await RequireJobAsync(workspace, jobId, cancellationToken).ConfigureAwait(false);

        if (job.Status == TranslationJobStatus.Completed && job.Items.All(HasCompletedOutput))
        {
            await WriteDebugAsync(job.Id, "job", $"Run skipped because job is {job.Status}.", null, cancellationToken).ConfigureAwait(false);
            return job;
        }

        if (job.Status == TranslationJobStatus.Cancelled)
        {
            await WriteDebugAsync(job.Id, "job", $"Run skipped because job is {job.Status}.", null, cancellationToken).ConfigureAwait(false);
            return job;
        }

        job = await EnsureJobItemsAsync(workspace, job, cancellationToken).ConfigureAwait(false);
        job = PrepareJobForRun(job);
        job = job with { Status = TranslationJobStatus.Running, UpdatedAtUtc = DateTimeOffset.UtcNow };
        await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
        await WriteDebugAsync(job.Id, "job", $"Job started with {job.Items.Count} segment(s).", $"Provider={job.ProviderProfile.Name} ({job.ProviderProfile.ProviderId}) Model={job.ProviderProfile.ModelId} Prompt={job.PromptProfile.Name}", cancellationToken).ConfigureAwait(false);

        var rateLimiter = new JobRateLimiter(NormalizeExecutionOptions(job.ExecutionOptions));

        foreach (var item in job.Items.OrderBy(item => ResolveItemChapterPath(job, item), StringComparer.OrdinalIgnoreCase).ThenBy(item => item.SegmentIndex))
        {
            cancellationToken.ThrowIfCancellationRequested();

            job = await RequireJobAsync(workspace, job.Id, cancellationToken).ConfigureAwait(false);

            if (job.Status == TranslationJobStatus.Paused)
            {
                return job;
            }

            if (job.Status == TranslationJobStatus.Cancelled)
            {
                return job;
            }

            var currentItem = job.Items.First(existing => existing.Id == item.Id);

            if (currentItem.Status == TranslationJobItemStatus.Completed && HasCompletedOutput(currentItem))
            {
                await WriteDebugAsync(job.Id, "segment", $"Skipped completed segment {currentItem.SegmentIndex:0000}.", Path.GetFileName(ResolveItemChapterPath(job, currentItem)), cancellationToken).ConfigureAwait(false);
                continue;
            }

            if (currentItem.Status == TranslationJobItemStatus.Completed)
            {
                currentItem = currentItem with
                {
                    Status = TranslationJobItemStatus.Pending,
                    OutputPath = null,
                    ErrorMessage = "Completed segment output was missing and will be regenerated."
                };
                job = ReplaceItem(job, currentItem) with { UpdatedAtUtc = DateTimeOffset.UtcNow };
                await AppendJobLogAsync(workspace, job.Id, $"Segment {currentItem.SegmentIndex:0000} output was missing; regenerating.", cancellationToken).ConfigureAwait(false);
                await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
            }

            var wait = await rateLimiter.WaitAsync(EstimateTokens(currentItem.SourceText), cancellationToken).ConfigureAwait(false);
            if (wait > TimeSpan.Zero)
            {
                await WriteDebugAsync(job.Id, "rate-limit", $"Waited {wait.TotalSeconds:N1}s for API rate limit.", $"RPM={job.ExecutionOptions.RequestsPerMinute} TPM={job.ExecutionOptions.TokensPerMinute} RPD={job.ExecutionOptions.RequestsPerDay}", cancellationToken).ConfigureAwait(false);
            }

            job = await ExecuteItemAsync(workspace, job, currentItem, cancellationToken).ConfigureAwait(false);
        }

        var finalStatus = job.Items.Any(item => item.Status == TranslationJobItemStatus.Failed)
            ? TranslationJobStatus.Failed
            : TranslationJobStatus.Completed;

        job = job with
        {
            Status = finalStatus,
            CurrentSegmentIndex = null,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
        await WriteDebugAsync(job.Id, "job", $"Job finished with status {job.Status}.", $"{job.CompletedSegments}/{job.TotalSegments} completed, {job.FailedSegments} failed.", cancellationToken).ConfigureAwait(false);
        return job;
    }

    private async Task<TranslationJob> EnsureJobItemsAsync(ProjectWorkspace workspace, TranslationJob job, CancellationToken cancellationToken)
    {
        if (job.Items.Count > 0)
        {
            return job;
        }

        var chapterPaths = ResolveJobChapterPaths(job);
        if (chapterPaths.Count == 0)
        {
            throw new InvalidOperationException("Translation job does not contain any chapter source file.");
        }

        var items = new List<TranslationJobItem>();
        var segmentSettings = CreateSegmentSettings(job);
        foreach (var chapterPath in chapterPaths)
        {
            var segmentPlan = await EnsureSegmentPlanAsync(workspace, chapterPath, segmentSettings, cancellationToken).ConfigureAwait(false);
            items.AddRange(segmentPlan.Segments.Select(segment => new TranslationJobItem
            {
                ChapterSourceFilePath = chapterPath,
                SegmentIndex = segment.SegmentIndex,
                SourceText = segment.SourceText
            }));
        }

        if (items.Count == 0)
        {
            throw new InvalidOperationException("Translation job could not generate segment items from the selected chapter(s).");
        }

        job = job with
        {
            ChapterSourceFilePath = string.IsNullOrWhiteSpace(job.ChapterSourceFilePath) ? chapterPaths[0] : job.ChapterSourceFilePath,
            ChapterSourceFilePaths = job.ChapterSourceFilePaths.Count == 0 ? chapterPaths : job.ChapterSourceFilePaths,
            Items = items,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await AppendJobLogAsync(workspace, job.Id, $"Generated {items.Count} segment item(s) automatically before running job.", cancellationToken).ConfigureAwait(false);
        await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
        return job;
    }

    private static IReadOnlyList<string> ResolveJobChapterPaths(TranslationJob job)
    {
        var chapterPaths = job.ChapterSourceFilePaths
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(Path.GetFullPath)
            .ToList();

        if (chapterPaths.Count == 0 && !string.IsNullOrWhiteSpace(job.ChapterSourceFilePath))
        {
            chapterPaths.Add(Path.GetFullPath(job.ChapterSourceFilePath));
        }

        return chapterPaths
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static SegmentSettings CreateSegmentSettings(TranslationJob job)
    {
        return new SegmentSettings
        {
            TargetTokens = job.SegmentTargetTokens,
            MaximumTokens = job.SegmentMaximumTokens,
            IncludeOverlapContext = job.SegmentIncludeOverlapContext,
            OverlapTokenLimit = job.SegmentOverlapTokenLimit
        };
    }

    public async Task<TranslationJob> PauseJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await RequireJobAsync(workspace, jobId, cancellationToken).ConfigureAwait(false);
        job = job with { Status = TranslationJobStatus.Paused, UpdatedAtUtc = DateTimeOffset.UtcNow };
        await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
        return job;
    }

    public async Task<TranslationJob> ResumeJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await RequireJobAsync(workspace, jobId, cancellationToken).ConfigureAwait(false);

        if (job.Status != TranslationJobStatus.Paused
            && job.Status != TranslationJobStatus.Failed
            && job.Status != TranslationJobStatus.Running)
        {
            return job;
        }

        job = job with
        {
            Status = TranslationJobStatus.Pending,
            Items = ResetRetryableFailedItems(job).ToList(),
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
        return await RunJobAsync(workspace, job.Id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TranslationJob> CancelJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await RequireJobAsync(workspace, jobId, cancellationToken).ConfigureAwait(false);
        job = job with
        {
            Status = TranslationJobStatus.Cancelled,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
        return job;
    }

    public async Task DeleteJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken = default)
    {
        _ = await RequireJobAsync(workspace, jobId, cancellationToken).ConfigureAwait(false);

        var outputRoot = GetSegmentOutputRoot(workspace, jobId);
        if (Directory.Exists(outputRoot))
        {
            Directory.Delete(outputRoot, recursive: true);
        }

        var jobWorkRoot = GetJobWorkRoot(workspace, jobId);
        if (Directory.Exists(jobWorkRoot))
        {
            Directory.Delete(jobWorkRoot, recursive: true);
        }

        File.Delete(GetJobPath(workspace, jobId));
    }

    private async Task<TranslationJob> ExecuteItemAsync(ProjectWorkspace workspace, TranslationJob job, TranslationJobItem item, CancellationToken cancellationToken)
    {
        var runningItem = item with { Status = TranslationJobItemStatus.Running, ErrorMessage = null };
        job = ReplaceItem(job, runningItem) with
        {
            CurrentSegmentIndex = item.SegmentIndex,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
        await WriteDebugAsync(job.Id, "segment", $"Segment {item.SegmentIndex:0000} started.", BuildSegmentDebugDetail(job, item), cancellationToken).ConfigureAwait(false);

        var executionOptions = NormalizeExecutionOptions(job.ExecutionOptions);
        Exception? lastException = null;

        for (var attempt = 1; attempt <= executionOptions.RetryCount; attempt++)
        {
            try
            {
                await WriteDebugAsync(job.Id, "request", $"Segment {item.SegmentIndex:0000} request attempt {attempt}/{executionOptions.RetryCount}.", TrimForDebug(item.SourceText), cancellationToken).ConfigureAwait(false);
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeoutCts.CancelAfter(TimeSpan.FromSeconds(executionOptions.TimeoutSeconds));

                var glossary = await LoadPreTranslationGlossaryAsync(workspace, job, executionOptions, timeoutCts.Token).ConfigureAwait(false);
                var glossaryApplyOptions = CreateGlossaryApplyOptions(executionOptions);
                var preTranslated = _glossaryApplyService.Apply(item.SourceText, glossary, glossaryApplyOptions);
                if (preTranslated.Matches.Count > 0 || preTranslated.SkippedOverlaps.Count > 0)
                {
                    await WriteDebugAsync(
                        job.Id,
                        "glossary",
                        $"Segment {item.SegmentIndex:0000} glossary applied {preTranslated.Matches.Count:N0} match(es), skipped {preTranslated.SkippedOverlaps.Count:N0} overlap(s).",
                        BuildGlossaryDebugDetail(preTranslated),
                        cancellationToken).ConfigureAwait(false);
                }

                var result = await _translationPipeline.TranslateSegmentAsync(new TranslationPipelineRequest
                {
                    Workspace = workspace,
                    SourceText = preTranslated.AppliedText,
                    ProviderProfile = job.ProviderProfile,
                    PromptProfile = job.PromptProfile,
                    JobId = job.Id,
                    ChapterSourceFilePath = ResolveItemChapterPath(job, item),
                    SegmentIndex = item.SegmentIndex,
                    ProviderAttemptLimit = 1
                }, timeoutCts.Token).ConfigureAwait(false);

                var translatedText = _glossaryApplyService.Restore(result.TranslatedText, preTranslated, glossaryApplyOptions);
                if (string.IsNullOrWhiteSpace(translatedText))
                {
                    throw new InvalidOperationException("Translation pipeline returned empty translated text.");
                }

                var outputPath = await WriteSegmentOutputAsync(workspace, job, item, translatedText, cancellationToken).ConfigureAwait(false);
                if (preTranslated.Matches.Count > 0 || preTranslated.SkippedOverlaps.Count > 0)
                {
                    await AppendGlossaryApplyReportAsync(workspace, job, item, glossary, preTranslated, translatedText, glossaryApplyOptions, cancellationToken).ConfigureAwait(false);
                }

                await WriteDebugAsync(job.Id, "response", $"Segment {item.SegmentIndex:0000} translated.", $"Output={outputPath}{Environment.NewLine}{TrimForDebug(translatedText)}", cancellationToken).ConfigureAwait(false);
                var completedItem = runningItem with
                {
                    Status = TranslationJobItemStatus.Completed,
                    OutputPath = outputPath,
                    RetryCount = runningItem.RetryCount + Math.Max(0, attempt - 1),
                    ErrorMessage = null
                };

                job = ReplaceItem(job, completedItem) with
                {
                    UpdatedAtUtc = DateTimeOffset.UtcNow
                };
                job = await TranslateChapterTitleIfReadyAsync(workspace, job, ResolveItemChapterPath(job, completedItem), cancellationToken).ConfigureAwait(false);
                await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
                return job;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastException = new TimeoutException($"Translation request timed out after {executionOptions.TimeoutSeconds} second(s).");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                lastException = ex;
            }

            if (attempt < executionOptions.RetryCount)
            {
                await AppendJobLogAsync(workspace, job.Id, $"Segment {item.SegmentIndex:0000} attempt {attempt} failed: {lastException?.Message}", cancellationToken).ConfigureAwait(false);
                await WriteDebugAsync(job.Id, "retry", $"Segment {item.SegmentIndex:0000} attempt {attempt} failed. Retrying.", lastException?.Message, cancellationToken).ConfigureAwait(false);
            }
        }

        if (lastException is not null)
        {
            var failedItem = runningItem with
            {
                Status = TranslationJobItemStatus.Failed,
                RetryCount = runningItem.RetryCount + executionOptions.RetryCount,
                ErrorMessage = lastException.Message
            };

            job = ReplaceItem(job, failedItem) with
            {
                LastErrorMessage = lastException.Message,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            await AppendJobLogAsync(workspace, job.Id, $"Segment {item.SegmentIndex:0000} failed: {lastException.Message}", cancellationToken).ConfigureAwait(false);
            await WriteDebugAsync(job.Id, "error", $"Segment {item.SegmentIndex:0000} failed.", lastException.Message, cancellationToken).ConfigureAwait(false);
            await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
            return job;
        }

        return job;
    }

    private static TranslationJob PrepareJobForRun(TranslationJob job)
    {
        return job with
        {
            Items = ResetRetryableFailedItems(job).ToList(),
            LastErrorMessage = null
        };
    }

    private static IEnumerable<TranslationJobItem> ResetRetryableFailedItems(TranslationJob job)
    {
        return job.Items.Select(item => item.Status == TranslationJobItemStatus.Failed
            ? item with { Status = TranslationJobItemStatus.Pending, ErrorMessage = null }
            : item);
    }

    private static bool HasCompletedOutput(TranslationJobItem item)
    {
        return !string.IsNullOrWhiteSpace(item.OutputPath) && File.Exists(item.OutputPath);
    }

    private static TranslationJob ReplaceItem(TranslationJob job, TranslationJobItem item)
    {
        return job with
        {
            Items = job.Items.Select(existing => existing.Id == item.Id ? item : existing).ToList()
        };
    }

    private async Task<TranslationJob> TranslateChapterTitleIfReadyAsync(ProjectWorkspace workspace, TranslationJob job, string chapterPath, CancellationToken cancellationToken)
    {
        var executionOptions = NormalizeExecutionOptions(job.ExecutionOptions);
        if (!executionOptions.EnableTranslatedChapterTitle
            || job.ProviderProfile.Category == ProviderCategory.MachineTranslation
            || job.TranslatedChapterTitles.ContainsKey(chapterPath)
            || !IsChapterComplete(job, chapterPath))
        {
            return job;
        }

        var rawTitle = await ReadChapterRawTitleAsync(chapterPath, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(rawTitle))
        {
            return job;
        }

        var chapterNumber = ParseChapterNumber(chapterPath);
        var previousTitle = ResolvePreviousTranslatedTitle(job, chapterPath);
        var prompt = BuildChapterTitlePrompt(executionOptions, chapterNumber, rawTitle, previousTitle);
        var result = await _translationPipeline.TranslateSegmentAsync(new TranslationPipelineRequest
        {
            Workspace = workspace,
            SourceText = rawTitle,
            ProviderProfile = job.ProviderProfile,
            PromptProfile = job.PromptProfile,
            JobId = job.Id,
            ChapterSourceFilePath = chapterPath,
            SegmentIndex = null,
            ProviderAttemptLimit = 1,
            PromptOverride = prompt
        }, cancellationToken).ConfigureAwait(false);
        var normalizedTitle = NormalizeTranslatedChapterTitle(result.TranslatedText, chapterNumber);
        if (string.IsNullOrWhiteSpace(normalizedTitle))
        {
            return job;
        }

        await WriteDebugAsync(job.Id, "title", $"Translated chapter title {chapterNumber:0000}.", $"{rawTitle}{Environment.NewLine}{normalizedTitle}", cancellationToken).ConfigureAwait(false);
        return job with
        {
            TranslatedChapterTitles = job.TranslatedChapterTitles
                .Append(new KeyValuePair<string, string>(chapterPath, normalizedTitle))
                .GroupBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Last().Value, StringComparer.OrdinalIgnoreCase),
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    private static bool IsChapterComplete(TranslationJob job, string chapterPath)
    {
        var items = job.Items
            .Where(item => string.Equals(ResolveItemChapterPath(job, item), chapterPath, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return items.Length > 0
            && items.All(item => item.Status == TranslationJobItemStatus.Completed && !string.IsNullOrWhiteSpace(item.OutputPath));
    }

    private static async Task<string> ReadChapterRawTitleAsync(string chapterPath, CancellationToken cancellationToken)
    {
        if (!File.Exists(chapterPath))
        {
            return string.Empty;
        }

        using var reader = new StreamReader(chapterPath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                return line.Trim();
            }
        }

        return string.Empty;
    }

    private static string ResolvePreviousTranslatedTitle(TranslationJob job, string chapterPath)
    {
        var chapterPaths = ResolveJobChapterPaths(job).ToList();
        var index = chapterPaths.FindIndex(path => string.Equals(path, chapterPath, StringComparison.OrdinalIgnoreCase));
        if (index <= 0)
        {
            return string.Empty;
        }

        var previousPath = chapterPaths[index - 1];
        return job.TranslatedChapterTitles.TryGetValue(previousPath, out var title) ? title : string.Empty;
    }

    private static string BuildChapterTitlePrompt(JobExecutionOptions options, int chapterNumber, string rawTitle, string previousTitle)
    {
        var prompt = string.IsNullOrWhiteSpace(options.ChapterTitlePrompt)
            ? "Translate and normalize the chapter title into Vietnamese. Return exactly one line using this format: Chương {number}: <translated title>. Do not add notes."
            : options.ChapterTitlePrompt.Trim();
        return string.Join(Environment.NewLine,
        [
            prompt.Replace("{number}", chapterNumber.ToString(), StringComparison.Ordinal),
            $"Current chapter number: {chapterNumber}",
            string.IsNullOrWhiteSpace(previousTitle) ? "Previous translated title: (none)" : $"Previous translated title: {previousTitle}",
            $"Raw source title: {rawTitle}"
        ]);
    }

    private static string NormalizeTranslatedChapterTitle(string value, int chapterNumber)
    {
        var line = value.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n')
            .Select(part => part.Trim())
            .FirstOrDefault(part => !string.IsNullOrWhiteSpace(part)) ?? string.Empty;
        return string.IsNullOrWhiteSpace(line) ? string.Empty : line;
    }

    private static int ParseChapterNumber(string chapterPath)
    {
        var match = LeadingNumberRegex().Match(Path.GetFileNameWithoutExtension(chapterPath));
        return match.Success && int.TryParse(match.Value, out var number) ? number : 0;
    }

    private static async Task<string> WriteSegmentOutputAsync(ProjectWorkspace workspace, TranslationJob job, TranslationJobItem item, string translatedText, CancellationToken cancellationToken)
    {
        var chapterNumber = Path.GetFileNameWithoutExtension(ResolveItemChapterPath(job, item));
        var outputRoot = Path.Combine(GetSegmentOutputRoot(workspace, job.Id), $"chapter-{chapterNumber}");
        Directory.CreateDirectory(outputRoot);

        var outputPath = Path.Combine(outputRoot, $"{item.SegmentIndex:0000}.txt");

        if (File.Exists(outputPath))
        {
            outputPath = Path.Combine(outputRoot, $"{item.SegmentIndex:0000}-{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}.txt");
        }

        await File.WriteAllTextAsync(outputPath, translatedText, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        return outputPath;
    }

    private static string ResolveItemChapterPath(TranslationJob job, TranslationJobItem item)
    {
        return string.IsNullOrWhiteSpace(item.ChapterSourceFilePath)
            ? job.ChapterSourceFilePath
            : item.ChapterSourceFilePath;
    }

    private async Task<TranslationJob> RequireJobAsync(ProjectWorkspace workspace, Guid jobId, CancellationToken cancellationToken)
    {
        return await LoadJobAsync(workspace, jobId, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Translation job was not found.", GetJobPath(workspace, jobId));
    }

    private static JobExecutionOptions NormalizeExecutionOptions(JobExecutionOptions options)
    {
        var requestsPerMinute = Math.Max(0, options.RequestsPerMinute);
        var tokensPerMinute = Math.Max(0, options.TokensPerMinute);
        var requestsPerDay = Math.Max(0, options.RequestsPerDay);
        var hasRateLimit = requestsPerMinute > 0 || tokensPerMinute > 0 || requestsPerDay > 0;

        return options with
        {
            TimeoutSeconds = Math.Clamp(options.TimeoutSeconds, 1, 3600),
            RetryCount = Math.Clamp(options.RetryCount, 1, 20),
            EnableApiRateLimit = options.EnableApiRateLimit && hasRateLimit,
            RequestsPerMinute = requestsPerMinute,
            TokensPerMinute = tokensPerMinute,
            RequestsPerDay = requestsPerDay,
            SpeedMode = string.IsNullOrWhiteSpace(options.SpeedMode) ? DefaultExecutionOptions.SpeedMode : options.SpeedMode.Trim(),
            PreTranslationGlossaryId = string.IsNullOrWhiteSpace(options.PreTranslationGlossaryId) ? null : options.PreTranslationGlossaryId.Trim(),
            PreTranslationGlossaryName = string.IsNullOrWhiteSpace(options.PreTranslationGlossaryName) ? null : options.PreTranslationGlossaryName.Trim(),
            SelectedPreTranslationGlossaryEntryIds = options.SelectedPreTranslationGlossaryEntryIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToArray()
        };
    }

    private async Task<TranslationJob> CreateGlossarySnapshotAsync(ProjectWorkspace workspace, TranslationJob job, JobExecutionOptions options, CancellationToken cancellationToken)
    {
        var glossary = await LoadLivePreTranslationGlossaryAsync(workspace, options, cancellationToken).ConfigureAwait(false);
        if (glossary is null)
        {
            return job;
        }

        var snapshot = glossary with
        {
            Id = Guid.NewGuid().ToString("N"),
            ProjectId = workspace.Metadata.Id.ToString("N"),
            Name = string.IsNullOrWhiteSpace(options.PreTranslationGlossaryName) ? glossary.Name : options.PreTranslationGlossaryName.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        var snapshotPath = GetGlossarySnapshotPath(workspace, job.Id);
        Directory.CreateDirectory(Path.GetDirectoryName(snapshotPath)!);
        await File.WriteAllTextAsync(snapshotPath, JsonConvert.SerializeObject(snapshot, JsonSettings), new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);

        return job with
        {
            GlossarySnapshotPath = snapshotPath,
            GlossarySnapshotId = snapshot.Id,
            GlossarySnapshotName = snapshot.Name,
            GlossarySnapshotEntryCount = snapshot.Entries.Count
        };
    }

    private async Task<CustomGlossary?> LoadPreTranslationGlossaryAsync(ProjectWorkspace workspace, TranslationJob job, JobExecutionOptions options, CancellationToken cancellationToken)
    {
        if (!options.EnablePreTranslationGlossary)
        {
            return null;
        }

        var defaultSnapshotPath = GetGlossarySnapshotPath(workspace, job.Id);
        if (File.Exists(defaultSnapshotPath))
        {
            var json = await File.ReadAllTextAsync(defaultSnapshotPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            return JsonConvert.DeserializeObject<CustomGlossary>(json, JsonSettings);
        }

        if (!string.IsNullOrWhiteSpace(job.GlossarySnapshotPath)
            && IsPathInsideWorkspace(workspace, job.GlossarySnapshotPath)
            && File.Exists(job.GlossarySnapshotPath))
        {
            var json = await File.ReadAllTextAsync(job.GlossarySnapshotPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            return JsonConvert.DeserializeObject<CustomGlossary>(json, JsonSettings);
        }

        return await LoadLivePreTranslationGlossaryAsync(workspace, options, cancellationToken).ConfigureAwait(false);
    }

    private async Task<CustomGlossary?> LoadLivePreTranslationGlossaryAsync(ProjectWorkspace workspace, JobExecutionOptions options, CancellationToken cancellationToken)
    {
        if (!options.EnablePreTranslationGlossary || string.IsNullOrWhiteSpace(options.PreTranslationGlossaryId))
        {
            return null;
        }

        var glossary = await _customGlossaryStore.LoadAsync(workspace, options.PreTranslationGlossaryId, cancellationToken).ConfigureAwait(false);
        if (glossary is null || !options.UseSelectedPreTranslationGlossaryEntriesOnly)
        {
            return glossary;
        }

        var selectedIds = options.SelectedPreTranslationGlossaryEntryIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToHashSet(StringComparer.Ordinal);
        if (selectedIds.Count == 0)
        {
            return glossary with { Entries = [] };
        }

        return glossary with
        {
            Entries = glossary.Entries
                .Where(entry => selectedIds.Contains(entry.Id))
                .ToArray()
        };
    }

    private static async Task AppendGlossaryApplyReportAsync(ProjectWorkspace workspace, TranslationJob job, TranslationJobItem item, CustomGlossary? glossary, GlossaryApplyResult result, string translatedText, GlossaryApplyOptions options, CancellationToken cancellationToken)
    {
        var shouldValidateRestoredTargets = options.ReplaceRawWithTags && options.RestoreTagsAfterTranslation;
        var report = new GlossaryApplyReport
        {
            JobId = job.Id,
            JobItemId = item.Id,
            ChapterSourceFilePath = ResolveItemChapterPath(job, item),
            SegmentIndex = item.SegmentIndex,
            GlossaryId = job.GlossarySnapshotId ?? glossary?.Id,
            GlossaryName = job.GlossarySnapshotName ?? glossary?.Name,
            AppliedCount = result.Matches.Count,
            SkippedOverlapCount = result.SkippedOverlaps.Count,
            MissingTargetTexts = shouldValidateRestoredTargets ? FindMissingGlossaryTargets(result, translatedText) : [],
            UnrestoredTokens = shouldValidateRestoredTargets ? FindUnrestoredGlossaryTokens(result, translatedText) : [],
            Matches = result.Matches,
            SkippedOverlaps = result.SkippedOverlaps
        };
        var reportPath = GetGlossaryApplyReportPath(workspace, job.Id);
        Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
        await File.AppendAllTextAsync(reportPath, JsonConvert.SerializeObject(report, Formatting.None, JsonSettings) + Environment.NewLine, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }

    private static IReadOnlyList<string> FindMissingGlossaryTargets(GlossaryApplyResult result, string translatedText)
    {
        return result.Matches
            .Select(match => match.TargetText)
            .Where(target => !string.IsNullOrWhiteSpace(target))
            .Distinct(StringComparer.Ordinal)
            .Where(target => !translatedText.Contains(target, StringComparison.Ordinal))
            .ToArray();
    }

    private static IReadOnlyList<string> FindUnrestoredGlossaryTokens(GlossaryApplyResult result, string translatedText)
    {
        return result.RestoreMap.Keys
            .Where(token => !string.IsNullOrWhiteSpace(token) && translatedText.Contains(token, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static GlossaryApplyOptions CreateGlossaryApplyOptions(JobExecutionOptions options)
    {
        return new GlossaryApplyOptions
        {
            ReplaceRawWithTags = options.ReplaceGlossaryRawWithTags,
            RestoreTagsAfterTranslation = options.RestoreGlossaryTagsAfterTranslation
        };
    }

    private static bool IsPathInsideWorkspace(ProjectWorkspace workspace, string path)
    {
        var workspaceRoot = Path.GetFullPath(workspace.RootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var fullPath = Path.GetFullPath(path);
        return fullPath.StartsWith(workspaceRoot, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task SaveJobAsync(ProjectWorkspace workspace, TranslationJob job, CancellationToken cancellationToken)
    {
        var jobPath = GetJobPath(workspace, job.Id);
        Directory.CreateDirectory(Path.GetDirectoryName(jobPath)!);
        var json = JsonConvert.SerializeObject(job, JsonSettings);
        await File.WriteAllTextAsync(jobPath, json, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }

    private static async Task AppendJobLogAsync(ProjectWorkspace workspace, Guid jobId, string message, CancellationToken cancellationToken)
    {
        var logPath = Path.Combine(workspace.RootPath, "logs", "jobs.log");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        await File.AppendAllTextAsync(logPath, $"{DateTimeOffset.UtcNow:O} {jobId:N} {message}{Environment.NewLine}", cancellationToken).ConfigureAwait(false);
    }

    private Task WriteDebugAsync(Guid jobId, string category, string message, string? detail, CancellationToken cancellationToken)
    {
        return _debugLog.WriteAsync(new JobDebugEvent
        {
            JobId = jobId,
            Category = category,
            Message = message,
            Detail = detail
        }, cancellationToken);
    }

    private static string BuildSegmentDebugDetail(TranslationJob job, TranslationJobItem item)
    {
        return string.Join(Environment.NewLine,
        [
            $"Chapter={Path.GetFileName(ResolveItemChapterPath(job, item))}",
            $"Characters={item.SourceText.Length}",
            TrimForDebug(item.SourceText)
        ]);
    }

    private static string BuildGlossaryDebugDetail(GlossaryApplyResult result)
    {
        var builder = new StringBuilder();
        foreach (var match in result.Matches.Take(50))
        {
            builder.AppendLine($"APPLIED {match.StartIndex}:{match.Length} {match.RawText} -> {match.Token}");
        }

        foreach (var match in result.SkippedOverlaps.Take(50))
        {
            builder.AppendLine($"SKIPPED overlap {match.StartIndex}:{match.Length} {match.RawText}");
        }

        return builder.ToString();
    }

    private static string TrimForDebug(string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();
        return normalized.Length <= 800 ? normalized : normalized[..800] + " ...";
    }

    private static string GetJobPath(ProjectWorkspace workspace, Guid jobId)
    {
        return Path.Combine(workspace.RootPath, "work", "jobs", $"{jobId:N}.json");
    }

    private static string GetJobWorkRoot(ProjectWorkspace workspace, Guid jobId)
    {
        return Path.Combine(workspace.RootPath, "work", "jobs", jobId.ToString("N"));
    }

    private static string GetGlossarySnapshotPath(ProjectWorkspace workspace, Guid jobId)
    {
        return Path.Combine(GetJobWorkRoot(workspace, jobId), "glossary-snapshot.json");
    }

    private static string GetGlossaryApplyReportPath(ProjectWorkspace workspace, Guid jobId)
    {
        return Path.Combine(GetJobWorkRoot(workspace, jobId), "glossary-apply-report.jsonl");
    }

    private static string GetSegmentOutputRoot(ProjectWorkspace workspace, Guid jobId)
    {
        return Path.Combine(workspace.RootPath, "translations", "raw", "segments", jobId.ToString("N"));
    }

    private static int EstimateTokens(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        var cjkCharacters = text.Count(character => character >= 0x4E00 && character <= 0x9FFF);
        var wordCount = WordRegex().Matches(text).Count;
        var remainingCharacters = Math.Max(text.Length - cjkCharacters, 0);

        return Math.Max(cjkCharacters + wordCount + remainingCharacters / 4, 1);
    }

    [GeneratedRegex("[\\p{L}\\p{N}_]+")]
    private static partial Regex WordRegex();

    [GeneratedRegex("^\\d+")]
    private static partial Regex LeadingNumberRegex();

    private sealed class JobRateLimiter
    {
        private readonly JobExecutionOptions _options;
        private DateTimeOffset _minuteWindowStartUtc = DateTimeOffset.UtcNow;
        private int _minuteRequests;
        private int _minuteTokens;
        private DateTimeOffset _dayWindowStartUtc = DateTimeOffset.UtcNow;
        private int _dayRequests;

        public JobRateLimiter(JobExecutionOptions options)
        {
            _options = options;
        }

        public async Task<TimeSpan> WaitAsync(int tokenCount, CancellationToken cancellationToken)
        {
            if (!_options.EnableApiRateLimit)
            {
                return TimeSpan.Zero;
            }

            var totalDelay = TimeSpan.Zero;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var now = DateTimeOffset.UtcNow;
                ResetWindows(now);

                var minuteLimitReached = (_options.RequestsPerMinute > 0 && _minuteRequests + 1 > _options.RequestsPerMinute)
                    || (_options.TokensPerMinute > 0 && _minuteTokens + tokenCount > _options.TokensPerMinute);
                var dayLimitReached = _options.RequestsPerDay > 0 && _dayRequests + 1 > _options.RequestsPerDay;

                if (!minuteLimitReached && !dayLimitReached)
                {
                    _minuteRequests++;
                    _minuteTokens += tokenCount;
                    _dayRequests++;
                    return totalDelay;
                }

                var delayUntil = minuteLimitReached
                    ? _minuteWindowStartUtc.AddMinutes(1)
                    : _dayWindowStartUtc.AddDays(1);
                var delay = delayUntil - now;
                if (delay < TimeSpan.FromMilliseconds(250))
                {
                    delay = TimeSpan.FromMilliseconds(250);
                }

                totalDelay += delay;
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
        }

        private void ResetWindows(DateTimeOffset now)
        {
            if (now - _minuteWindowStartUtc >= TimeSpan.FromMinutes(1))
            {
                _minuteWindowStartUtc = now;
                _minuteRequests = 0;
                _minuteTokens = 0;
            }

            if (now - _dayWindowStartUtc >= TimeSpan.FromDays(1))
            {
                _dayWindowStartUtc = now;
                _dayRequests = 0;
            }
        }
    }
}
