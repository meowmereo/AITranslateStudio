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

        foreach (var job in jobs.Where(job => job.Status == TranslationJobStatus.Completed && job.Items.All(item => !string.IsNullOrWhiteSpace(item.OutputPath))))
        {
            var chapterNumber = ParseChapterNumber(job.ChapterSourceFilePath);
            var existing = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false);

            if (existing is null)
            {
                await CreateDraftFromJobAsync(workspace, job, cancellationToken).ConfigureAwait(false);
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
            await WriteVersionAsync(workspace, chapterNumber, chapter.DraftPath, versionType, cancellationToken).ConfigureAwait(false);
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

    public async Task<ReviewChapter> ApproveChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
    {
        var chapter = await LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", MetadataPath(workspace, chapterNumber));
        var text = await File.ReadAllTextAsync(chapter.DraftPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        var finalPath = FinalPath(workspace, chapterNumber);
        Directory.CreateDirectory(Path.GetDirectoryName(finalPath)!);
        await File.WriteAllTextAsync(finalPath, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        await WriteVersionAsync(workspace, chapterNumber, finalPath, ReviewVersionType.Final, cancellationToken).ConfigureAwait(false);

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

    private async Task<ReviewChapter> CreateDraftFromJobAsync(ProjectWorkspace workspace, TranslationJob job, CancellationToken cancellationToken)
    {
        var chapterNumber = ParseChapterNumber(job.ChapterSourceFilePath);
        var draftPath = DraftPath(workspace, chapterNumber);
        Directory.CreateDirectory(Path.GetDirectoryName(draftPath)!);

        var segmentTexts = new List<string>();
        foreach (var item in job.Items.OrderBy(item => item.SegmentIndex))
        {
            var outputPath = item.OutputPath ?? throw new InvalidOperationException($"Segment {item.SegmentIndex:0000} has no output path.");
            segmentTexts.Add(await File.ReadAllTextAsync(outputPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false));
        }

        var text = string.Join(Environment.NewLine + Environment.NewLine, segmentTexts.Select(text => text.Trim()).Where(text => text.Length > 0));
        await File.WriteAllTextAsync(draftPath, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        await WriteVersionFromTextAsync(workspace, chapterNumber, text, ReviewVersionType.RawTranslation, cancellationToken).ConfigureAwait(false);

        var chapter = new ReviewChapter
        {
            ChapterNumber = chapterNumber,
            Title = Path.GetFileNameWithoutExtension(job.ChapterSourceFilePath),
            SourceFilePath = job.ChapterSourceFilePath,
            DraftPath = draftPath,
            Status = ReviewChapterStatus.Translated,
            WordCount = CountWords(text)
        };
        await SaveMetadataAsync(workspace, chapter, cancellationToken).ConfigureAwait(false);
        return chapter;
    }

    private static async Task WriteVersionAsync(ProjectWorkspace workspace, int chapterNumber, string sourcePath, ReviewVersionType versionType, CancellationToken cancellationToken)
    {
        var text = await File.ReadAllTextAsync(sourcePath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        await WriteVersionFromTextAsync(workspace, chapterNumber, text, versionType, cancellationToken).ConfigureAwait(false);
    }

    private static async Task WriteVersionFromTextAsync(ProjectWorkspace workspace, int chapterNumber, string text, ReviewVersionType versionType, CancellationToken cancellationToken)
    {
        var version = new ReviewVersion
        {
            ChapterNumber = chapterNumber,
            VersionType = versionType
        };
        var versionRoot = VersionRoot(workspace, chapterNumber);
        Directory.CreateDirectory(versionRoot);
        var baseName = $"{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}-{versionType.ToString().ToLowerInvariant()}-{version.Id:N}";
        var textPath = Path.Combine(versionRoot, baseName + ".txt");
        var metadataPath = Path.Combine(versionRoot, baseName + ".json");
        await File.WriteAllTextAsync(textPath, text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(metadataPath, JsonConvert.SerializeObject(version with { FilePath = textPath }, JsonSettings), new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }

    private static async Task SaveMetadataAsync(ProjectWorkspace workspace, ReviewChapter chapter, CancellationToken cancellationToken)
    {
        var metadataPath = MetadataPath(workspace, chapter.ChapterNumber);
        Directory.CreateDirectory(Path.GetDirectoryName(metadataPath)!);
        await File.WriteAllTextAsync(metadataPath, JsonConvert.SerializeObject(chapter, JsonSettings), new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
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

    private static string MetadataRoot(ProjectWorkspace workspace) => Path.Combine(workspace.RootPath, "reviews", "queue");

    private static string MetadataPath(ProjectWorkspace workspace, int chapterNumber) => Path.Combine(MetadataRoot(workspace), $"chapter-{chapterNumber:0000}.json");

    private static string DraftPath(ProjectWorkspace workspace, int chapterNumber) => Path.Combine(workspace.RootPath, "translations", "polished", $"chapter-{chapterNumber:0000}.txt");

    private static string FinalPath(ProjectWorkspace workspace, int chapterNumber) => Path.Combine(workspace.RootPath, "translations", "final", $"chapter-{chapterNumber:0000}.txt");

    private static string VersionRoot(ProjectWorkspace workspace, int chapterNumber) => Path.Combine(workspace.RootPath, "reviews", "versions", $"chapter-{chapterNumber:0000}");

    [GeneratedRegex(@"\d+")]
    private static partial Regex ChapterNumberRegex();

    [GeneratedRegex(@"\S+")]
    private static partial Regex WordRegex();
}
