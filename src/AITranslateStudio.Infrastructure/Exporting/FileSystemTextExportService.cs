using AITranslateStudio.Application.Exporting;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Reviews;
using AITranslateStudio.Core.Exporting;
using AITranslateStudio.Core.Reviews;
using System.Text;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.Exporting;

public sealed partial class FileSystemTextExportService : ITextExportService
{
    private readonly IReviewService _reviewService;

    public FileSystemTextExportService(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    public async Task<TextExportResult> ExportAsync(ProjectWorkspace workspace, TextExportOptions options, CancellationToken cancellationToken = default)
    {
        if (!options.ExportPerChapterFiles && !options.ExportMergedNovel)
        {
            throw new InvalidOperationException("Select at least one TXT export mode.");
        }

        var targetRoot = string.IsNullOrWhiteSpace(options.TargetDirectory)
            ? Path.Combine(workspace.RootPath, "exports", "txt")
            : Path.GetFullPath(options.TargetDirectory);
        Directory.CreateDirectory(targetRoot);

        var chapters = (await _reviewService.LoadReviewQueueAsync(workspace, cancellationToken).ConfigureAwait(false))
            .Where(chapter => ShouldExport(chapter, options.Scope))
            .OrderBy(chapter => chapter.ChapterNumber)
            .ToArray();

        if (chapters.Length == 0)
        {
            throw new InvalidOperationException(options.Scope == TextExportScope.ApprovedOnly
                ? "No approved chapters are available for TXT export."
                : "No translated chapters are available for TXT export.");
        }

        var exportedFiles = new List<string>();
        var warnings = new List<string>();
        var chapterBlocks = new List<string>();

        foreach (var chapter in chapters)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var text = await ReadExportTextAsync(chapter, options.Scope, cancellationToken).ConfigureAwait(false);
            var titledText = BuildChapterText(chapter, text);
            chapterBlocks.Add(titledText);

            if (options.ExportPerChapterFiles)
            {
                var chapterPath = Path.Combine(targetRoot, $"{chapter.ChapterNumber:0000}-{SanitizeFileName(chapter.Title)}.txt");
                await File.WriteAllTextAsync(chapterPath, titledText, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
                exportedFiles.Add(chapterPath);
            }
        }

        if (options.ExportMergedNovel)
        {
            var mergedPath = Path.Combine(targetRoot, "full_novel.txt");
            var mergedText = string.Join(Environment.NewLine + Environment.NewLine, chapterBlocks);
            await File.WriteAllTextAsync(mergedPath, mergedText, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
            exportedFiles.Add(mergedPath);
        }

        await AppendExportLogAsync(workspace, $"TXT export completed. Chapters={chapters.Length} Files={exportedFiles.Count}", cancellationToken).ConfigureAwait(false);

        return new TextExportResult
        {
            ChapterCount = chapters.Length,
            ExportedFiles = exportedFiles,
            Warnings = warnings
        };
    }

    private static bool ShouldExport(ReviewChapter chapter, TextExportScope scope)
    {
        return scope == TextExportScope.AllTranslated
            ? chapter.Status is ReviewChapterStatus.Translated or ReviewChapterStatus.Reviewing or ReviewChapterStatus.Approved or ReviewChapterStatus.Exported
            : chapter.Status is ReviewChapterStatus.Approved or ReviewChapterStatus.Exported;
    }

    private static async Task<string> ReadExportTextAsync(ReviewChapter chapter, TextExportScope scope, CancellationToken cancellationToken)
    {
        var path = scope == TextExportScope.ApprovedOnly
            ? chapter.FinalPath
            : chapter.FinalPath ?? chapter.DraftPath;

        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            throw new FileNotFoundException("Export source text was not found.", path ?? chapter.DraftPath);
        }

        return await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
    }

    private static string BuildChapterText(ReviewChapter chapter, string text)
    {
        var title = string.IsNullOrWhiteSpace(chapter.Title)
            ? $"Chapter {chapter.ChapterNumber:0000}"
            : chapter.Title.Trim();

        return $"{title}{Environment.NewLine}{Environment.NewLine}{NormalizeText(text)}";
    }

    private static string NormalizeText(string text)
    {
        return text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\n", Environment.NewLine, StringComparison.Ordinal)
            .Trim();
    }

    private static string SanitizeFileName(string value)
    {
        var sanitized = InvalidFileNameCharactersRegex().Replace(value.Trim(), "-");
        sanitized = WhitespaceRegex().Replace(sanitized, " ").Trim();
        return string.IsNullOrWhiteSpace(sanitized) ? "chapter" : sanitized;
    }

    private static async Task AppendExportLogAsync(ProjectWorkspace workspace, string message, CancellationToken cancellationToken)
    {
        var logPath = Path.Combine(workspace.RootPath, "logs", "exports.log");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        await File.AppendAllTextAsync(logPath, $"{DateTimeOffset.UtcNow:O} {message}{Environment.NewLine}", cancellationToken).ConfigureAwait(false);
    }

    [GeneratedRegex(@"[<>:""/\\|?*\x00-\x1F]")]
    private static partial Regex InvalidFileNameCharactersRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
