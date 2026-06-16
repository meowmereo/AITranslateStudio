using AITranslateStudio.Application.Jobs;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Reviews;
using AITranslateStudio.Core.Jobs;
using AITranslateStudio.Core.Reviews;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Text;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.Reviews;

public sealed partial class FileSystemReviewService : IReviewService
{
    private sealed record ReviewableJobChapterEntry(TranslationJob Job, string ChapterSourceFilePath, int ChapterNumber);

    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Formatting = Formatting.Indented,
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    private readonly ITranslationJobService _jobService;

    public FileSystemReviewService(ITranslationJobService jobService)
    {
        _jobService = jobService;
    }

    public async Task<IReadOnlyList<ReviewChapter>> LoadReviewQueueAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        var jobs = await _jobService.LoadJobsAsync(workspace, cancellationToken).ConfigureAwait(false);

        foreach (var entry in ResolveLatestReviewableJobEntries(jobs))
        {
            var chapterNumber = ParseChapterNumber(entry.ChapterSourceFilePath);
            if (IsReviewChapterDeletedForJob(workspace, chapterNumber, entry.Job))
            {
                continue;
            }

            var existing = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false);

            if (existing is null)
            {
                ClearReviewChapterDeletedMarker(workspace, chapterNumber);
                await CreateDraftFromJobAsync(workspace, entry.Job, entry.ChapterSourceFilePath, cancellationToken).ConfigureAwait(false);
            }
            else if (ShouldRefreshDraftFromJob(existing, entry.Job))
            {
                ClearReviewChapterDeletedMarker(workspace, chapterNumber);
                await RefreshDraftFromJobAsync(workspace, existing, entry.Job, entry.ChapterSourceFilePath, cancellationToken).ConfigureAwait(false);
            }
        }

        var metadataRoot = MetadataRoot(workspace);
        if (!Directory.Exists(metadataRoot))
        {
            return [];
        }

        var chapters = new List<ReviewChapter>();
        foreach (var metadataPath in Directory.EnumerateFiles(metadataRoot, "chapter-*.json").OrderBy(path => path))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var json = await File.ReadAllTextAsync(metadataPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            var chapter = JsonConvert.DeserializeObject<ReviewChapter>(json, JsonSettings);

            if (chapter is not null)
            {
                chapters.Add(chapter);
            }
        }

        return chapters.OrderBy(chapter => chapter.ChapterNumber).ToArray();
    }

    private static IReadOnlyList<ReviewableJobChapterEntry> ResolveLatestReviewableJobEntries(IReadOnlyList<TranslationJob> jobs)
    {
        return jobs
            .Where(job => job.JobType == TranslationJobType.Translate && job.Status != TranslationJobStatus.Cancelled)
            .SelectMany(job => ResolveJobChapterEntries(job)
                .Where(entry => IsChapterTranslationComplete(job, entry.ChapterSourceFilePath)))
            .GroupBy(entry => entry.ChapterNumber)
            .Select(group => group
                .OrderByDescending(entry => entry.Job.UpdatedAtUtc)
                .ThenByDescending(entry => entry.Job.CreatedAtUtc)
                .ThenByDescending(entry => entry.Job.Id)
                .First())
            .OrderBy(entry => entry.ChapterNumber)
            .ToArray();
    }

    public async Task<ReviewChapter?> LoadReviewChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
    {
        var metadataPath = MetadataPath(workspace, chapterNumber);

        if (!File.Exists(metadataPath))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(metadataPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        return JsonConvert.DeserializeObject<ReviewChapter>(json, JsonSettings);
    }

    public async Task<string> LoadDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
    {
        var chapter = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, chapterNumber));

        return await File.ReadAllTextAsync(chapter.DraftPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ReviewChapter> SaveDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, string text, ReviewVersionType versionType = ReviewVersionType.ManualEdit, CancellationToken cancellationToken = default)
    {
        var chapter = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, chapterNumber));

        if (chapter.IsApprovedLocked)
        {
            throw new InvalidOperationException("Approved chapter is locked and cannot be edited.");
        }

        if (File.Exists(chapter.DraftPath))
        {
            await WriteVersionAsync(workspace, chapterNumber, chapter.DraftPath, versionType, "Before manual edit", cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        await File.WriteAllTextAsync(chapter.DraftPath, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        var updated = chapter with
        {
            Status = ReviewChapterStatus.Reviewing,
            WordCount = CountWords(text),
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SaveMetadataAsync(workspace, updated, cancellationToken).ConfigureAwait(false);
        return updated;
    }

    public async Task<ReviewChapter> MarkReviewingAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
    {
        var chapter = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, chapterNumber));

        if (chapter.IsApprovedLocked)
        {
            throw new InvalidOperationException("Approved chapter is locked. Reopen it before marking it as reviewing.");
        }

        var updated = chapter with
        {
            Status = ReviewChapterStatus.Reviewing,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SaveMetadataAsync(workspace, updated, cancellationToken).ConfigureAwait(false);
        return updated;
    }

    public async Task<ReviewChapter> RejectChapterAsync(ProjectWorkspace workspace, int chapterNumber, string reason, CancellationToken cancellationToken = default)
    {
        var chapter = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, chapterNumber));

        if (chapter.IsApprovedLocked)
        {
            throw new InvalidOperationException("Approved chapter is locked. Reopen it before rejecting it.");
        }

        var updated = chapter with
        {
            Status = ReviewChapterStatus.Translated,
            ReviewNote = string.IsNullOrWhiteSpace(reason) ? "Rejected for revision." : reason.Trim(),
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SaveMetadataAsync(workspace, updated, cancellationToken).ConfigureAwait(false);
        return updated;
    }

    public async Task<ReviewChapter> ReopenChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
    {
        var chapter = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, chapterNumber));

        if (!string.IsNullOrWhiteSpace(chapter.FinalPath) && File.Exists(chapter.FinalPath))
        {
            await WriteVersionAsync(workspace, chapterNumber, chapter.FinalPath, ReviewVersionType.ApprovedVersion, "Approved text before reopen", cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        var updated = chapter with
        {
            Status = ReviewChapterStatus.Reviewing,
            IsApprovedLocked = false,
            ReviewNote = "Reopened for editing.",
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SaveMetadataAsync(workspace, updated, cancellationToken).ConfigureAwait(false);
        return updated;
    }

    public async Task<ReviewChapter> ApproveChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
    {
        var chapter = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, chapterNumber));
        var text = await File.ReadAllTextAsync(chapter.DraftPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        var finalPath = FinalPath(workspace, chapterNumber);
        Directory.CreateDirectory(Path.GetDirectoryName(finalPath)!);
        await File.WriteAllTextAsync(finalPath, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        await WriteVersionAsync(workspace, chapterNumber, finalPath, ReviewVersionType.Final, "Approved final text", cancellationToken: cancellationToken).ConfigureAwait(false);

        var updated = chapter with
        {
            Status = ReviewChapterStatus.Approved,
            FinalPath = finalPath,
            IsApprovedLocked = true,
            WordCount = CountWords(text),
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SaveMetadataAsync(workspace, updated, cancellationToken).ConfigureAwait(false);
        return updated;
    }

    public async Task<IReadOnlyList<ReviewVersion>> LoadVersionsAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
    {
        var versionRoot = VersionRoot(workspace, chapterNumber);
        if (!Directory.Exists(versionRoot))
        {
            return [];
        }

        var versions = new List<ReviewVersion>();
        foreach (var metadataPath in Directory.EnumerateFiles(versionRoot, "*.json").OrderByDescending(File.GetLastWriteTimeUtc))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var json = await File.ReadAllTextAsync(metadataPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            var version = JsonConvert.DeserializeObject<ReviewVersion>(json, JsonSettings);

            if (version is not null)
            {
                versions.Add(version);
            }
        }

        return versions;
    }

    public async Task<ReviewVersion> CreateVersionAsync(ProjectWorkspace workspace, int chapterNumber, ReviewVersionType versionType, string notes = "", string author = "AI Translate Studio", CancellationToken cancellationToken = default)
    {
        var chapter = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, chapterNumber));

        if (!File.Exists(chapter.DraftPath))
        {
            throw new FileNotFoundException("Review draft text was not found.", chapter.DraftPath);
        }

        return await WriteVersionAsync(workspace, chapterNumber, chapter.DraftPath, versionType, notes, author, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ReviewChapter> RestoreVersionAsync(ProjectWorkspace workspace, int chapterNumber, Guid versionId, CancellationToken cancellationToken = default)
    {
        var chapter = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, chapterNumber));

        if (chapter.IsApprovedLocked)
        {
            throw new InvalidOperationException("Approved chapter is locked. Reopen it before restoring a version.");
        }

        var version = (await LoadVersionsAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false))
            .FirstOrDefault(version => version.Id == versionId)
            ?? throw new FileNotFoundException("Review version was not found.", versionId.ToString("N"));

        if (!File.Exists(version.FilePath))
        {
            throw new FileNotFoundException("Review version text was not found.", version.FilePath);
        }

        if (File.Exists(chapter.DraftPath))
        {
            await WriteVersionAsync(workspace, chapterNumber, chapter.DraftPath, ReviewVersionType.ManualEdit, $"Before restoring {version.VersionType}", cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        var text = await File.ReadAllTextAsync(version.FilePath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(chapter.DraftPath, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);

        var updated = chapter with
        {
            Status = ReviewChapterStatus.Reviewing,
            WordCount = CountWords(text),
            ReviewNote = $"Restored version {version.VersionType}.",
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SaveMetadataAsync(workspace, updated, cancellationToken).ConfigureAwait(false);
        return updated;
    }

    public async Task DeleteReviewChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await MarkReviewChapterDeletedAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false);
        DeleteFileIfExists(MetadataPath(workspace, chapterNumber));
        DeleteFileIfExists(DraftPath(workspace, chapterNumber));
        DeleteFileIfExists(FinalPath(workspace, chapterNumber));
        DeleteDirectoryIfExists(VersionRoot(workspace, chapterNumber));
        DeleteDirectoryIfExists(PatchRoot(workspace, chapterNumber));
    }

    public async Task ClearReviewQueueAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        var chapterNumbers = new HashSet<int>();

        if (Directory.Exists(MetadataRoot(workspace)))
        {
            foreach (var metadataPath in Directory.EnumerateFiles(MetadataRoot(workspace), "chapter-*.json"))
            {
                cancellationToken.ThrowIfCancellationRequested();
                chapterNumbers.Add(ParseChapterNumber(metadataPath));
            }
        }

        var jobs = await _jobService.LoadJobsAsync(workspace, cancellationToken).ConfigureAwait(false);
        foreach (var entry in ResolveLatestReviewableJobEntries(jobs))
        {
            chapterNumbers.Add(entry.ChapterNumber);
        }

        foreach (var chapterNumber in chapterNumbers.Where(number => number >= 0))
        {
            await MarkReviewChapterDeletedAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false);
        }

        DeleteDirectoryIfExists(MetadataRoot(workspace));
        DeleteDirectoryIfExists(Path.Combine(workspace.RootPath, "reviews", "versions"));
        DeleteDirectoryIfExists(PatchesRoot(workspace));
        DeleteDirectoryIfExists(Path.Combine(workspace.RootPath, "translations", "polished"));
        DeleteDirectoryIfExists(Path.Combine(workspace.RootPath, "translations", "final"));
    }

    public async Task<ReviewPatch> CreatePatchAsync(ProjectWorkspace workspace, ReviewPatch patch, CancellationToken cancellationToken = default)
    {
        ValidatePatch(patch);

        if (await LoadReviewChapterAsync(workspace, patch.ChapterNumber, cancellationToken).ConfigureAwait(false) is null)
        {
            throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, patch.ChapterNumber));
        }

        var savedPatch = patch with
        {
            Status = ReviewPatchStatus.Pending,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SavePatchAsync(workspace, savedPatch, cancellationToken).ConfigureAwait(false);
        await AppendPatchHistoryAsync(workspace, savedPatch, "created", cancellationToken).ConfigureAwait(false);
        return savedPatch;
    }

    public async Task<ReviewPatch> UpdatePatchAsync(ProjectWorkspace workspace, ReviewPatch patch, CancellationToken cancellationToken = default)
    {
        ValidatePatch(patch);
        var existing = await RequirePatchAsync(workspace, patch.Id, cancellationToken).ConfigureAwait(false);

        if (existing.Status is ReviewPatchStatus.Applied or ReviewPatchStatus.Rejected)
        {
            throw new InvalidOperationException("Only pending or accepted patches can be edited.");
        }

        var updated = patch with
        {
            Status = existing.Status,
            CreatedAtUtc = existing.CreatedAtUtc,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SavePatchAsync(workspace, updated, cancellationToken).ConfigureAwait(false);
        await AppendPatchHistoryAsync(workspace, updated, "edited", cancellationToken).ConfigureAwait(false);
        return updated;
    }

    public async Task<IReadOnlyList<ReviewPatch>> LoadPatchesAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
    {
        var patchRoot = PatchRoot(workspace, chapterNumber);
        if (!Directory.Exists(patchRoot))
        {
            return [];
        }

        var patches = new List<ReviewPatch>();
        foreach (var patchPath in Directory.EnumerateFiles(patchRoot, "*.json").OrderByDescending(File.GetLastWriteTimeUtc))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var json = await File.ReadAllTextAsync(patchPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            var patch = JsonConvert.DeserializeObject<ReviewPatch>(json, JsonSettings);

            if (patch is not null)
            {
                patches.Add(patch);
            }
        }

        return patches;
    }

    public async Task<ReviewPatchPreview> PreviewPatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default)
    {
        var patch = await RequirePatchAsync(workspace, patchId, cancellationToken).ConfigureAwait(false);
        var text = await LoadDraftTextAsync(workspace, patch.ChapterNumber, cancellationToken).ConfigureAwait(false);
        var warnings = new List<string>();

        if (patch.Status is ReviewPatchStatus.Applied or ReviewPatchStatus.Rejected)
        {
            warnings.Add($"Patch is {patch.Status}.");
        }

        var matchCount = CountOccurrences(text, patch.Find);
        if (matchCount == 0)
        {
            warnings.Add("Find text does not exist in the target chapter.");
        }
        else if (matchCount > 1)
        {
            warnings.Add("Find text appears more than once; exact MVP patch apply requires a single match.");
        }

        var after = matchCount == 1 ? text.Replace(patch.Find, patch.Replace, StringComparison.Ordinal) : text;

        return new ReviewPatchPreview
        {
            PatchId = patch.Id,
            CanApply = warnings.Count == 0,
            Before = text,
            After = after,
            DiffText = BuildDiffText(patch),
            Warnings = warnings
        };
    }

    public async Task<ReviewPatch> AcceptPatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default)
    {
        var patch = await RequirePatchAsync(workspace, patchId, cancellationToken).ConfigureAwait(false);
        var chapter = await LoadReviewChapterAsync(workspace, patch.ChapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, patch.ChapterNumber));

        if (chapter.IsApprovedLocked)
        {
            throw new InvalidOperationException("Approved chapter is locked and cannot be patched.");
        }

        var preview = await PreviewPatchAsync(workspace, patchId, cancellationToken).ConfigureAwait(false);
        if (!preview.CanApply)
        {
            throw new InvalidOperationException($"Patch cannot be applied: {string.Join(" ", preview.Warnings)}");
        }

        await SaveDraftTextAsync(workspace, patch.ChapterNumber, preview.After, ReviewVersionType.PatchApplied, cancellationToken).ConfigureAwait(false);
        var applied = patch with
        {
            Status = ReviewPatchStatus.Applied,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SavePatchAsync(workspace, applied, cancellationToken).ConfigureAwait(false);
        await AppendPatchHistoryAsync(workspace, applied, "applied", cancellationToken).ConfigureAwait(false);
        return applied;
    }

    public async Task<ReviewPatch> RejectPatchAsync(ProjectWorkspace workspace, Guid patchId, string reason, CancellationToken cancellationToken = default)
    {
        var patch = await RequirePatchAsync(workspace, patchId, cancellationToken).ConfigureAwait(false);

        if (patch.Status == ReviewPatchStatus.Applied)
        {
            throw new InvalidOperationException("Applied patches cannot be rejected.");
        }

        var rejected = patch with
        {
            Status = ReviewPatchStatus.Rejected,
            Reason = string.IsNullOrWhiteSpace(reason) ? patch.Reason : $"{patch.Reason} | Rejected: {reason.Trim()}",
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SavePatchAsync(workspace, rejected, cancellationToken).ConfigureAwait(false);
        await AppendPatchHistoryAsync(workspace, rejected, "rejected", cancellationToken).ConfigureAwait(false);
        return rejected;
    }

    public async Task DeletePatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default)
    {
        var patchPath = await RequirePatchPathAsync(workspace, patchId, cancellationToken).ConfigureAwait(false);
        var patch = await ReadPatchAsync(patchPath, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review patch was not found.", patchId.ToString("N"));

        File.Delete(patchPath);
        await AppendPatchHistoryAsync(workspace, patch, "deleted", cancellationToken).ConfigureAwait(false);
    }

    private async Task<ReviewChapter> CreateDraftFromJobAsync(ProjectWorkspace workspace, TranslationJob job, string chapterSourceFilePath, CancellationToken cancellationToken)
    {
        var chapterNumber = ResolveJobChapterNumber(job, chapterSourceFilePath);
        var draftPath = DraftPath(workspace, chapterNumber);
        Directory.CreateDirectory(Path.GetDirectoryName(draftPath)!);
        var text = await BuildDraftTextFromJobAsync(job, chapterSourceFilePath, cancellationToken).ConfigureAwait(false);
        var title = ResolveReviewTitle(job, chapterSourceFilePath, text, Path.GetFileNameWithoutExtension(chapterSourceFilePath), chapterNumber);

        await File.WriteAllTextAsync(draftPath, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        await WriteVersionFromTextAsync(workspace, chapterNumber, text, ReviewVersionType.RawTranslation, "Initial translated draft", cancellationToken: cancellationToken).ConfigureAwait(false);

        var chapter = new ReviewChapter
        {
            ChapterNumber = chapterNumber,
            Title = title,
            SourceFilePath = chapterSourceFilePath,
            DraftPath = draftPath,
            Status = ReviewChapterStatus.Translated,
            WordCount = CountWords(text),
            ReviewNote = $"Imported from translation job {job.Id:N}."
        };
        await SaveMetadataAsync(workspace, chapter, cancellationToken).ConfigureAwait(false);
        return chapter;
    }

    private async Task<ReviewChapter> RefreshDraftFromJobAsync(ProjectWorkspace workspace, ReviewChapter chapter, TranslationJob job, string chapterSourceFilePath, CancellationToken cancellationToken)
    {
        if (File.Exists(chapter.DraftPath))
        {
            await WriteVersionAsync(workspace, chapter.ChapterNumber, chapter.DraftPath, ReviewVersionType.RawTranslation, "Raw translation before refresh", cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        var text = await BuildDraftTextFromJobAsync(job, chapterSourceFilePath, cancellationToken).ConfigureAwait(false);
        var title = ResolveReviewTitle(job, chapterSourceFilePath, text, chapter.Title, chapter.ChapterNumber);
        Directory.CreateDirectory(Path.GetDirectoryName(chapter.DraftPath)!);
        await File.WriteAllTextAsync(chapter.DraftPath, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        await WriteVersionFromTextAsync(workspace, chapter.ChapterNumber, text, ReviewVersionType.RawTranslation, $"Refreshed from translation job {job.Id:N}", cancellationToken: cancellationToken).ConfigureAwait(false);

        var updated = chapter with
        {
            Title = title,
            SourceFilePath = chapterSourceFilePath,
            Status = ReviewChapterStatus.Translated,
            WordCount = CountWords(text),
            ReviewNote = $"Refreshed from translation job {job.Id:N}.",
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };
        await SaveMetadataAsync(workspace, updated, cancellationToken).ConfigureAwait(false);
        return updated;
    }

    private static bool ShouldRefreshDraftFromJob(ReviewChapter chapter, TranslationJob job)
    {
        return chapter.Status == ReviewChapterStatus.Translated
            && !chapter.IsApprovedLocked
            && job.UpdatedAtUtc > chapter.UpdatedAtUtc;
    }

    private static async Task<string> BuildDraftTextFromJobAsync(TranslationJob job, string chapterSourceFilePath, CancellationToken cancellationToken)
    {
        var segmentTexts = new List<string>();
        foreach (var item in job.Items
            .Where(item => string.Equals(ResolveItemChapterPath(job, item), chapterSourceFilePath, StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item.SegmentIndex))
        {
            var outputPath = item.OutputPath ?? throw new InvalidOperationException($"Segment {item.SegmentIndex:0000} has no output path.");
            segmentTexts.Add(await File.ReadAllTextAsync(outputPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false));
        }

        return string.Join(Environment.NewLine + Environment.NewLine, segmentTexts.Select(text => text.Trim()).Where(text => text.Length > 0));
    }

    private static bool IsChapterTranslationComplete(TranslationJob job, string chapterSourceFilePath)
    {
        var chapterItems = job.Items
            .Where(item => string.Equals(ResolveItemChapterPath(job, item), chapterSourceFilePath, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return chapterItems.Length > 0
            && chapterItems.All(item => item.Status == TranslationJobItemStatus.Completed
                && !string.IsNullOrWhiteSpace(item.OutputPath)
                && File.Exists(item.OutputPath));
    }

    private static string NormalizeTranslatedChapterTitle(string translatedText, string fallbackTitle, int chapterNumber)
    {
        var firstLine = GetFirstNonEmptyLine(translatedText);
        var candidate = string.IsNullOrWhiteSpace(firstLine) ? fallbackTitle : firstLine;
        candidate = WhitespaceRegex().Replace(candidate.Trim(), " ");
        candidate = StripLeadingBookOrVolume(candidate);
        candidate = StripLeadingChapterMarker(candidate);
        candidate = candidate.Trim(' ', ':', '：', '-', '–', '—', '.', '。');

        return string.IsNullOrWhiteSpace(candidate)
            ? $"Chương {chapterNumber}"
            : $"Chương {chapterNumber}: {candidate}";
    }

    private static string ResolveReviewTitle(TranslationJob job, string chapterSourceFilePath, string translatedText, string fallbackTitle, int chapterNumber)
    {
        var title = ResolveTranslatedJobTitle(job, chapterSourceFilePath);
        return string.IsNullOrWhiteSpace(title)
            ? NormalizeTranslatedChapterTitle(translatedText, fallbackTitle, chapterNumber)
            : title.Trim();
    }

    private static string ResolveTranslatedJobTitle(TranslationJob job, string chapterSourceFilePath)
    {
        if (job.TranslatedChapterTitles.TryGetValue(chapterSourceFilePath, out var title))
        {
            return title;
        }

        return job.TranslatedChapterTitles
            .FirstOrDefault(pair => string.Equals(pair.Key, chapterSourceFilePath, StringComparison.OrdinalIgnoreCase))
            .Value ?? string.Empty;
    }

    private static string GetFirstNonEmptyLine(string text)
    {
        using var reader = new StringReader(text);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                return line.Trim();
            }
        }

        return string.Empty;
    }

    private static string StripLeadingBookOrVolume(string title)
    {
        var current = title;
        while (true)
        {
            var stripped = LeadingBookOrVolumeRegex().Replace(current, string.Empty, 1).Trim();
            if (string.Equals(stripped, current, StringComparison.Ordinal))
            {
                return current;
            }

            current = stripped;
        }
    }

    private static string StripLeadingChapterMarker(string title)
    {
        return LeadingChapterMarkerRegex().Replace(title, string.Empty, 1);
    }

    private static async Task<ReviewVersion> WriteVersionAsync(ProjectWorkspace workspace, int chapterNumber, string sourcePath, ReviewVersionType versionType, string notes = "", string author = "AI Translate Studio", CancellationToken cancellationToken = default)
    {
        var text = await File.ReadAllTextAsync(sourcePath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        return await WriteVersionFromTextAsync(workspace, chapterNumber, text, versionType, notes, author, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<ReviewVersion> WriteVersionFromTextAsync(ProjectWorkspace workspace, int chapterNumber, string text, ReviewVersionType versionType, string notes = "", string author = "AI Translate Studio", CancellationToken cancellationToken = default)
    {
        var version = new ReviewVersion
        {
            ChapterNumber = chapterNumber,
            VersionType = versionType,
            Author = string.IsNullOrWhiteSpace(author) ? "AI Translate Studio" : author.Trim(),
            Notes = notes.Trim()
        };
        var versionRoot = VersionRoot(workspace, chapterNumber);
        Directory.CreateDirectory(versionRoot);
        var baseName = $"{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}-{versionType.ToString().ToLowerInvariant()}-{version.Id:N}";
        var textPath = Path.Combine(versionRoot, baseName + ".txt");
        var metadataPath = Path.Combine(versionRoot, baseName + ".json");
        await File.WriteAllTextAsync(textPath, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(metadataPath, JsonConvert.SerializeObject(version with { FilePath = textPath }, JsonSettings), new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        return version with { FilePath = textPath };
    }

    private static async Task SaveMetadataAsync(ProjectWorkspace workspace, ReviewChapter chapter, CancellationToken cancellationToken)
    {
        var metadataPath = MetadataPath(workspace, chapter.ChapterNumber);
        Directory.CreateDirectory(Path.GetDirectoryName(metadataPath)!);
        await File.WriteAllTextAsync(metadataPath, JsonConvert.SerializeObject(chapter, JsonSettings), new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }

    private static async Task MarkReviewChapterDeletedAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken)
    {
        var markerPath = DeletedMarkerPath(workspace, chapterNumber);
        Directory.CreateDirectory(Path.GetDirectoryName(markerPath)!);
        await File.WriteAllTextAsync(markerPath, DateTimeOffset.UtcNow.ToString("O"), Encoding.UTF8, cancellationToken).ConfigureAwait(false);
    }

    private static bool IsReviewChapterDeletedForJob(ProjectWorkspace workspace, int chapterNumber, TranslationJob job)
    {
        var markerPath = DeletedMarkerPath(workspace, chapterNumber);
        if (!File.Exists(markerPath))
        {
            return false;
        }

        var text = File.ReadAllText(markerPath, Encoding.UTF8).Trim();
        if (!DateTimeOffset.TryParse(text, out var deletedAtUtc))
        {
            return true;
        }

        return job.UpdatedAtUtc <= deletedAtUtc;
    }

    private static void ClearReviewChapterDeletedMarker(ProjectWorkspace workspace, int chapterNumber)
    {
        DeleteFileIfExists(DeletedMarkerPath(workspace, chapterNumber));
    }

    private static void DeleteFileIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void DeleteDirectoryIfExists(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private async Task<ReviewPatch> RequirePatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken)
    {
        var patchPath = await RequirePatchPathAsync(workspace, patchId, cancellationToken).ConfigureAwait(false);
        return await ReadPatchAsync(patchPath, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review patch was not found.", patchId.ToString("N"));
    }

    private static async Task<string> RequirePatchPathAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(PatchesRoot(workspace)))
        {
            throw new FileNotFoundException("Review patch was not found.", patchId.ToString("N"));
        }

        foreach (var patchPath in Directory.EnumerateFiles(PatchesRoot(workspace), "*.json", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var patch = await ReadPatchAsync(patchPath, cancellationToken).ConfigureAwait(false);

            if (patch?.Id == patchId)
            {
                return patchPath;
            }
        }

        throw new FileNotFoundException("Review patch was not found.", patchId.ToString("N"));
    }

    private static async Task<ReviewPatch?> ReadPatchAsync(string patchPath, CancellationToken cancellationToken)
    {
        var json = await File.ReadAllTextAsync(patchPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        return JsonConvert.DeserializeObject<ReviewPatch>(json, JsonSettings);
    }

    private static async Task SavePatchAsync(ProjectWorkspace workspace, ReviewPatch patch, CancellationToken cancellationToken)
    {
        var patchPath = PatchPath(workspace, patch);
        Directory.CreateDirectory(Path.GetDirectoryName(patchPath)!);
        await File.WriteAllTextAsync(patchPath, JsonConvert.SerializeObject(patch, JsonSettings), new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }

    private static async Task AppendPatchHistoryAsync(ProjectWorkspace workspace, ReviewPatch patch, string action, CancellationToken cancellationToken)
    {
        var historyPath = Path.Combine(PatchesRoot(workspace), "history.log");
        Directory.CreateDirectory(Path.GetDirectoryName(historyPath)!);
        var line = $"{DateTimeOffset.UtcNow:O}\t{patch.ChapterNumber:0000}\t{patch.Id:N}\t{action}\t{patch.Status}{Environment.NewLine}";
        await File.AppendAllTextAsync(historyPath, line, cancellationToken).ConfigureAwait(false);
    }

    private static void ValidatePatch(ReviewPatch patch)
    {
        if (patch.ChapterNumber < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(patch), "Patch chapter number must be non-negative.");
        }

        if (string.IsNullOrWhiteSpace(patch.Find))
        {
            throw new ArgumentException("Patch find text is required.", nameof(patch));
        }
    }

    private static string BuildDiffText(ReviewPatch patch)
    {
        return string.Join(Environment.NewLine,
        [
            $"Reason: {patch.Reason}",
            $"- {patch.Find}",
            $"+ {patch.Replace}"
        ]);
    }

    private static int CountOccurrences(string text, string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return 0;
        }

        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static int ParseChapterNumber(string chapterSourceFilePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(chapterSourceFilePath);
        var match = ChapterNumberRegex().Match(fileName);
        return match.Success && int.TryParse(match.Value, out var number) ? number : 0;
    }

    private static int CountWords(string text)
    {
        return WordRegex().Matches(text).Count;
    }

    private static IReadOnlyList<ReviewableJobChapterEntry> ResolveJobChapterEntries(TranslationJob job)
    {
        var usedNumbers = new HashSet<int>();
        var entries = new List<ReviewableJobChapterEntry>();
        var chapterPaths = ResolveJobChapterPaths(job);

        for (var index = 0; index < chapterPaths.Count; index++)
        {
            var chapterPath = chapterPaths[index];
            var chapterNumber = ParseChapterNumber(chapterPath);

            if (chapterNumber <= 0 || !usedNumbers.Add(chapterNumber))
            {
                chapterNumber = index + 1;
                while (!usedNumbers.Add(chapterNumber))
                {
                    chapterNumber++;
                }
            }

            entries.Add(new ReviewableJobChapterEntry(job, chapterPath, chapterNumber));
        }

        return entries;
    }

    private static int ResolveJobChapterNumber(TranslationJob job, string chapterSourceFilePath)
    {
        return ResolveJobChapterEntries(job)
            .FirstOrDefault(entry => string.Equals(entry.ChapterSourceFilePath, chapterSourceFilePath, StringComparison.OrdinalIgnoreCase))
            ?.ChapterNumber ?? ParseChapterNumber(chapterSourceFilePath);
    }

    private static IReadOnlyList<string> ResolveJobChapterPaths(TranslationJob job)
    {
        if (job.ChapterSourceFilePaths.Count > 0)
        {
            return job.ChapterSourceFilePaths;
        }

        return string.IsNullOrWhiteSpace(job.ChapterSourceFilePath) ? [] : [job.ChapterSourceFilePath];
    }

    private static string ResolveItemChapterPath(TranslationJob job, TranslationJobItem item)
    {
        return string.IsNullOrWhiteSpace(item.ChapterSourceFilePath)
            ? job.ChapterSourceFilePath
            : item.ChapterSourceFilePath;
    }

    private static string MetadataRoot(ProjectWorkspace workspace) => Path.Combine(workspace.RootPath, "reviews", "queue");

    private static string MetadataPath(ProjectWorkspace workspace, int chapterNumber) => Path.Combine(MetadataRoot(workspace), $"chapter-{chapterNumber:0000}.json");

    private static string DraftPath(ProjectWorkspace workspace, int chapterNumber) => Path.Combine(workspace.RootPath, "translations", "polished", $"chapter-{chapterNumber:0000}.txt");

    private static string FinalPath(ProjectWorkspace workspace, int chapterNumber) => Path.Combine(workspace.RootPath, "translations", "final", $"chapter-{chapterNumber:0000}.txt");

    private static string VersionRoot(ProjectWorkspace workspace, int chapterNumber) => Path.Combine(workspace.RootPath, "reviews", "versions", $"chapter-{chapterNumber:0000}");

    private static string PatchesRoot(ProjectWorkspace workspace) => Path.Combine(workspace.RootPath, "reviews", "patches");

    private static string PatchRoot(ProjectWorkspace workspace, int chapterNumber) => Path.Combine(PatchesRoot(workspace), $"chapter-{chapterNumber:0000}");

    private static string PatchPath(ProjectWorkspace workspace, ReviewPatch patch) => Path.Combine(PatchRoot(workspace, patch.ChapterNumber), $"{patch.Id:N}.json");

    private static string DeletedMarkerPath(ProjectWorkspace workspace, int chapterNumber) => Path.Combine(workspace.RootPath, "reviews", "deleted", $"chapter-{chapterNumber:0000}.marker");

    [GeneratedRegex(@"\d+")]
    private static partial Regex ChapterNumberRegex();

    [GeneratedRegex(@"\S+")]
    private static partial Regex WordRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"^\s*(?:(?:quyển|tập|volume|vol\.?|book)\s*[\divxlcdmIVXLCDM一二三四五六七八九十百千零〇]+|第\s*[\d一二三四五六七八九十百千零〇]+\s*[卷部])\s*[:：.\-–—]?\s*", RegexOptions.IgnoreCase)]
    private static partial Regex LeadingBookOrVolumeRegex();

    [GeneratedRegex(@"^\s*(?:(?:chương|chapter|chap\.?)\s*[\divxlcdmIVXLCDM一二三四五六七八九十百千零〇]+|第\s*[\d一二三四五六七八九十百千零〇]+\s*章)\s*[:：.\-–—]?\s*", RegexOptions.IgnoreCase)]
    private static partial Regex LeadingChapterMarkerRegex();
}
