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
        var chaptersRoot = GetChaptersRoot(workspace);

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
            AddMergedChapterCandidateWarning(filePath, text, warnings);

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

    public async Task<SplitMergedChapterResult> SplitMergedChapterAsync(ProjectWorkspace workspace, string sourceFilePath, CancellationToken cancellationToken = default)
    {
        var chaptersRoot = GetChaptersRoot(workspace);
        var safeSourceFilePath = ResolveChapterPath(chaptersRoot, sourceFilePath);
        var text = await File.ReadAllTextAsync(safeSourceFilePath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        var sections = SplitMergedSections(text);

        if (sections.Count <= 1)
        {
            return new SplitMergedChapterResult(safeSourceFilePath, []);
        }

        var backupPath = await BackupSourceChapterAsync(workspace, safeSourceFilePath, cancellationToken).ConfigureAwait(false);
        File.Delete(safeSourceFilePath);

        var created = new List<ChapterMetadata>();

        foreach (var section in sections)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var chapterNumber = section.ChapterNumber ?? GetNextChapterNumber(chaptersRoot);
            var chapterPath = GetAvailableChapterPath(chaptersRoot, chapterNumber);
            await File.WriteAllTextAsync(chapterPath, section.Text, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);

            created.Add(new ChapterMetadata
            {
                ChapterNumber = DetectChapterNumber(chapterPath) ?? chapterNumber,
                Title = DetectTitle(section.Text, chapterNumber),
                SourceFilePath = chapterPath,
                CharacterCount = section.Text.Length
            });
        }

        return new SplitMergedChapterResult(backupPath, created);
    }

    public async Task RenameChapterAsync(ProjectWorkspace workspace, string sourceFilePath, string title, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Chapter title cannot be empty.", nameof(title));
        }

        var chaptersRoot = GetChaptersRoot(workspace);
        var safeSourceFilePath = ResolveChapterPath(chaptersRoot, sourceFilePath);
        var text = await File.ReadAllTextAsync(safeSourceFilePath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        var lines = NormalizeLines(text);
        var firstContentIndex = Array.FindIndex(lines, line => !string.IsNullOrWhiteSpace(line));

        if (firstContentIndex < 0)
        {
            lines = [title.Trim()];
        }
        else
        {
            lines[firstContentIndex] = title.Trim();
        }

        await File.WriteAllTextAsync(safeSourceFilePath, string.Join(Environment.NewLine, lines).Trim(), new UTF8Encoding(false), cancellationToken)
            .ConfigureAwait(false);
    }

    public Task ReorderChapterAsync(ProjectWorkspace workspace, string sourceFilePath, int chapterNumber, CancellationToken cancellationToken = default)
    {
        if (chapterNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(chapterNumber), "Chapter number must be greater than zero.");
        }

        var chaptersRoot = GetChaptersRoot(workspace);
        var safeSourceFilePath = ResolveChapterPath(chaptersRoot, sourceFilePath);
        var targetPath = GetAvailableChapterPath(chaptersRoot, chapterNumber, safeSourceFilePath);

        if (!string.Equals(safeSourceFilePath, targetPath, StringComparison.OrdinalIgnoreCase))
        {
            File.Move(safeSourceFilePath, targetPath);
        }

        return Task.CompletedTask;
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
        var firstLine = NormalizeLines(text)
            .Select(line => line.Trim())
            .FirstOrDefault(line => !string.IsNullOrWhiteSpace(line));

        if (!string.IsNullOrWhiteSpace(firstLine))
        {
            return firstLine.Length <= 120 ? firstLine : firstLine[..120];
        }

        return detectedNumber is null ? "Untitled Chapter" : $"Chapter {detectedNumber.Value:0000}";
    }

    private static IReadOnlyList<MergedChapterSection> SplitMergedSections(string text)
    {
        var lines = NormalizeLines(text);
        var sections = new List<MergedChapterSection>();
        var currentLines = new List<string>();
        int? currentNumber = null;

        foreach (var line in lines)
        {
            var match = MergedChapterHeadingRegex().Match(line.Trim());

            if (match.Success && currentLines.Count > 0)
            {
                AddSection(sections, currentNumber, currentLines);
                currentLines.Clear();
            }

            if (match.Success)
            {
                currentNumber = ExtractHeadingNumber(match.Value);
            }

            currentLines.Add(line);
        }

        AddSection(sections, currentNumber, currentLines);
        return sections;
    }

    private static void AddSection(List<MergedChapterSection> sections, int? chapterNumber, IReadOnlyCollection<string> lines)
    {
        var text = string.Join(Environment.NewLine, lines).Trim();

        if (!string.IsNullOrWhiteSpace(text))
        {
            sections.Add(new MergedChapterSection(chapterNumber, text));
        }
    }

    private static int? ExtractHeadingNumber(string heading)
    {
        var match = HeadingNumberRegex().Match(heading);

        return match.Success && int.TryParse(match.Value, out var number)
            ? number
            : null;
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

    private static void AddMergedChapterCandidateWarning(string filePath, string text, List<ChapterWarning> warnings)
    {
        var headingCount = NormalizeLines(text)
            .Select(line => line.Trim())
            .Count(line => MergedChapterHeadingRegex().IsMatch(line));

        if (headingCount <= 1)
        {
            return;
        }

        warnings.Add(new ChapterWarning(
            ChapterWarningType.MergedChapterCandidate,
            $"{Path.GetFileName(filePath)} contains {headingCount} chapter headings and may need splitting."));
    }

    private static string[] NormalizeLines(string text)
    {
        return text
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');
    }

    private static int GetNextChapterNumber(string chaptersRoot)
    {
        var maxChapterNumber = Directory.EnumerateFiles(chaptersRoot, "*.txt")
            .Select(path => DetectChapterNumber(path) ?? 0)
            .DefaultIfEmpty(0)
            .Max();

        return maxChapterNumber + 1;
    }

    private static string GetChaptersRoot(ProjectWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        var chaptersRoot = Path.Combine(workspace.RootPath, "source", "chapters");
        Directory.CreateDirectory(chaptersRoot);
        return chaptersRoot;
    }

    private static string ResolveChapterPath(string chaptersRoot, string sourceFilePath)
    {
        if (string.IsNullOrWhiteSpace(sourceFilePath))
        {
            throw new ArgumentException("Source file path is required.", nameof(sourceFilePath));
        }

        var fullPath = Path.GetFullPath(sourceFilePath);
        var rootPath = Path.GetFullPath(chaptersRoot);

        if (!fullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
        {
            throw new FileNotFoundException("Chapter source file was not found inside the project chapter folder.", sourceFilePath);
        }

        return fullPath;
    }

    private static string GetAvailableChapterPath(string chaptersRoot, int chapterNumber, string? currentPath = null)
    {
        var candidate = Path.Combine(chaptersRoot, $"{chapterNumber:0000}.txt");

        if (!File.Exists(candidate) || string.Equals(Path.GetFullPath(candidate), currentPath, StringComparison.OrdinalIgnoreCase))
        {
            return candidate;
        }

        var index = 1;

        while (true)
        {
            candidate = Path.Combine(chaptersRoot, $"{chapterNumber:0000}-{index}.txt");

            if (!File.Exists(candidate))
            {
                return candidate;
            }

            index++;
        }
    }

    private static async Task<string> BackupSourceChapterAsync(ProjectWorkspace workspace, string sourceFilePath, CancellationToken cancellationToken)
    {
        var backupRoot = Path.Combine(workspace.RootPath, "work", "cache", "chapter-splits", DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmssfff"));
        Directory.CreateDirectory(backupRoot);

        var backupPath = Path.Combine(backupRoot, Path.GetFileName(sourceFilePath));
        await using var source = File.OpenRead(sourceFilePath);
        await using var destination = File.Create(backupPath);
        await source.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);
        return backupPath;
    }

    [GeneratedRegex("^(?<number>\\d+)")]
    private static partial Regex LeadingNumberRegex();

    [GeneratedRegex("^(?:Chương\\s+\\d+|Chapter\\s+\\d+|第\\s*\\d+\\s*章)\\b", RegexOptions.IgnoreCase)]
    private static partial Regex MergedChapterHeadingRegex();

    [GeneratedRegex("\\d+")]
    private static partial Regex HeadingNumberRegex();

    private sealed record DiscoveredChapter(
        string SourceFilePath,
        int? ChapterNumber,
        string Title,
        int CharacterCount);

    private sealed record MergedChapterSection(
        int? ChapterNumber,
        string Text);
}
