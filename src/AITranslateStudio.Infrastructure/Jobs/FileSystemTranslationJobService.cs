using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Application.Translation;
using AITranslateStudio.Core.Jobs;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Providers;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Text;

namespace AITranslateStudio.Infrastructure.Jobs;

public sealed class FileSystemTranslationJobService : ITranslationJobService
{
    private const int MaxRetries = 3;

    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Formatting = Formatting.Indented,
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    private readonly ISegmentService _segmentService;
    private readonly ITranslationPipeline _translationPipeline;

    public FileSystemTranslationJobService(
        ISegmentService segmentService,
        ITranslationPipeline translationPipeline)
    {
        _segmentService = segmentService;
        _translationPipeline = translationPipeline;
    }

    public async Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, string chapterSourceFilePath, ProviderProfile providerProfile, PromptProfile promptProfile, CancellationToken cancellationToken = default)
    {
        return await CreateTranslateJobAsync(workspace, [chapterSourceFilePath], providerProfile, promptProfile, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TranslationJob> CreateTranslateJobAsync(ProjectWorkspace workspace, IReadOnlyList<string> chapterSourceFilePaths, ProviderProfile providerProfile, PromptProfile promptProfile, CancellationToken cancellationToken = default)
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
            var segmentPlan = await _segmentService.LoadPlanAsync(workspace, chapterPath, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException($"Create a current segment plan before creating a translate job for {Path.GetFileName(chapterPath)}.");

            items.AddRange(segmentPlan.Segments.Select(segment => new TranslationJobItem
            {
                ChapterSourceFilePath = chapterPath,
                SegmentIndex = segment.SegmentIndex,
                SourceText = segment.SourceText
            }));
        }

        var job = new TranslationJob
        {
            JobType = TranslationJobType.Translate,
            Status = TranslationJobStatus.Pending,
            ChapterSourceFilePath = distinctChapterPaths[0],
            ChapterSourceFilePaths = distinctChapterPaths,
            ProviderProfile = providerProfile,
            PromptProfile = promptProfile,
            Items = items
        };

        await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
        return job;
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

        if (job.Status is TranslationJobStatus.Completed or TranslationJobStatus.Cancelled)
        {
            return job;
        }

        job = job with { Status = TranslationJobStatus.Running, UpdatedAtUtc = DateTimeOffset.UtcNow };
        await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);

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

            if (currentItem.Status == TranslationJobItemStatus.Completed)
            {
                continue;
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
        return job;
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

        if (job.Status != TranslationJobStatus.Paused && job.Status != TranslationJobStatus.Failed)
        {
            return job;
        }

        var resetItems = job.Items.Select(item => item.Status == TranslationJobItemStatus.Failed && item.RetryCount < MaxRetries
            ? item with { Status = TranslationJobItemStatus.Pending, ErrorMessage = null }
            : item).ToList();

        job = job with
        {
            Status = TranslationJobStatus.Pending,
            Items = resetItems,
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

        try
        {
            var result = await _translationPipeline.TranslateSegmentAsync(new TranslationPipelineRequest
            {
                Workspace = workspace,
                SourceText = item.SourceText,
                ProviderProfile = job.ProviderProfile,
                PromptProfile = job.PromptProfile
            }, cancellationToken).ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(result.TranslatedText))
            {
                throw new InvalidOperationException("Translation pipeline returned empty translated text.");
            }

            var outputPath = await WriteSegmentOutputAsync(workspace, job, item, result.TranslatedText, cancellationToken).ConfigureAwait(false);
            var completedItem = runningItem with
            {
                Status = TranslationJobItemStatus.Completed,
                OutputPath = outputPath,
                ErrorMessage = null
            };

            job = ReplaceItem(job, completedItem) with
            {
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
            return job;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var failedItem = runningItem with
            {
                Status = TranslationJobItemStatus.Failed,
                RetryCount = runningItem.RetryCount + 1,
                ErrorMessage = ex.Message
            };

            job = ReplaceItem(job, failedItem) with
            {
                LastErrorMessage = ex.Message,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            await AppendJobLogAsync(workspace, job.Id, $"Segment {item.SegmentIndex:0000} failed: {ex.Message}", cancellationToken).ConfigureAwait(false);
            await SaveJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
            return job;
        }
    }

    private static TranslationJob ReplaceItem(TranslationJob job, TranslationJobItem item)
    {
        return job with
        {
            Items = job.Items.Select(existing => existing.Id == item.Id ? item : existing).ToList()
        };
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

    private static string GetJobPath(ProjectWorkspace workspace, Guid jobId)
    {
        return Path.Combine(workspace.RootPath, "work", "jobs", $"{jobId:N}.json");
    }

    private static string GetSegmentOutputRoot(ProjectWorkspace workspace, Guid jobId)
    {
        return Path.Combine(workspace.RootPath, "translations", "raw", "segments", jobId.ToString("N"));
    }
}
