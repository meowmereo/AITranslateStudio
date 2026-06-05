using AITranslateStudio.Application.Chapters;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Chapters;
using System.Text;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.Chapters;

public sealed partial class FileSystemChapterService : IChapterService
{
    public async Task<ChapterCatalog> LoadCatalogAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        var chaptersRoot = Path.Combine(workspace.RootPath, "source", "chapters");

        if (!Directory.Exists(chaptersRoot))
        {
            return new ChapterCatalog([], []);
        }

        var discovered = new List<DiscoveredChapter>();
        var warnings = new List<ChapterWarning>();

        foreach (var filePath in Directory.EnumerateFiles(chaptersRoot, "*.txt").OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var text = await File.ReadAllTextAsync(filePath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            var detectedNumber = DetectChapterNumber(filePath);

            if (string.IsNullOrWhiteSpace(text))
            {
                warnings.Add(new ChapterWarning(ChapterWarningType.EmptySourceFile, $"{Path.GetFileName(filePath)} is empty."));
                continue;
            }

            var title = DetectTitle(text, detectedNumber);
            discovered.Add(new DiscoveredChapter(filePath, detectedNumber, title, text.Length));

            if (detectedNumber is null)
            {
                warnings.Add(new ChapterWarning(ChapterWarningType.UnnumberedChapter, $"{Path.GetFileName(filePath)} has no chapter number."));
            }
        }

        AddDuplicateWarnings(discovered, warnings);
        AddMissingWarnings(discovered, warnings);

        var chapters = discovered
            .OrderBy(chapter => chapter.ChapterNumber ?? int.MaxValue)
            .ThenBy(chapter => chapter.SourceFilePath, StringComparer.OrdinalIgnoreCase)
            .Select((chapter, index) => new ChapterMetadata
            {
                ChapterNumber = chapter.ChapterNumber ?? index + 1,
                Title = chapter.Title,
                SourceFilePath = chapter.SourceFilePath,
                CharacterCount = chapter.CharacterCount
            })
            .ToList();

        return new ChapterCatalog(chapters, warnings);
    }

    private static int? DetectChapterNumber(string filePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);
        var match = LeadingNumberRegex().Match(fileName);

        return match.Success && int.TryParse(match.Groups["number"].Value, out var number)
            ? number
            : null;
    }

    private static string DetectTitle(string text, int? detectedNumber)
    {
        var firstLine = text
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(firstLine))
        {
            return firstLine.Length <= 120 ? firstLine : firstLine[..120];
        }

        return detectedNumber is null ? "Untitled Chapter" : $"Chapter {detectedNumber.Value:0000}";
    }

    private static void AddDuplicateWarnings(IReadOnlyCollection<DiscoveredChapter> chapters, List<ChapterWarning> warnings)
    {
        foreach (var group in chapters.Where(chapter => chapter.ChapterNumber is not null).GroupBy(chapter => chapter.ChapterNumber!.Value))
        {
            if (group.Count() <= 1)
            {
                continue;
            }

            warnings.Add(new ChapterWarning(
                ChapterWarningType.DuplicateChapterNumber,
                $"Chapter number {group.Key:0000} appears {group.Count()} times."));
        }
    }

    private static void AddMissingWarnings(IReadOnlyCollection<DiscoveredChapter> chapters, List<ChapterWarning> warnings)
    {
        var numbers = chapters
            .Select(chapter => chapter.ChapterNumber)
            .Where(number => number is not null)
            .Select(number => number!.Value)
            .Distinct()
            .Order()
            .ToList();

        if (numbers.Count <= 1)
        {
            return;
        }

        for (var number = numbers[0]; number <= numbers[^1]; number++)
        {
            if (!numbers.Contains(number))
            {
                warnings.Add(new ChapterWarning(
                    ChapterWarningType.MissingChapterNumber,
                    $"Chapter number {number:0000} is missing."));
            }
        }
    }

    [GeneratedRegex("^(?<number>\\d+)")]
    private static partial Regex LeadingNumberRegex();

    private sealed record DiscoveredChapter(
        string SourceFilePath,
        int? ChapterNumber,
        string Title,
        int CharacterCount);
}
