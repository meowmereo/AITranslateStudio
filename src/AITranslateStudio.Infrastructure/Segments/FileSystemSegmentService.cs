using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Core.Segments;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.Segments;

public sealed partial class FileSystemSegmentService : ISegmentService
{
    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Formatting = Formatting.Indented,
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    public async Task<SegmentPlan> CreatePlanAsync(ProjectWorkspace workspace, string chapterSourceFilePath, SegmentSettings settings, CancellationToken cancellationToken = default)
    {
        ValidateSettings(settings);

        var safeChapterPath = ResolveChapterPath(workspace, chapterSourceFilePath);
        var sourceText = NormalizeText(await File.ReadAllTextAsync(safeChapterPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false));
        var chunks = SplitText(sourceText, settings);
        var segments = chunks.Select((chunk, index) => CreateSegment(sourceText, chunks, chunk, index, settings)).ToList();

        var plan = new SegmentPlan
        {
            ChapterSourceFilePath = safeChapterPath,
            ChapterSourceHash = ComputeHash(sourceText),
            Settings = settings,
            Segments = segments
        };

        var planPath = GetPlanPath(workspace, safeChapterPath);
        Directory.CreateDirectory(Path.GetDirectoryName(planPath)!);
        await File.WriteAllTextAsync(planPath, JsonConvert.SerializeObject(plan, JsonSettings), new UTF8Encoding(false), cancellationToken)
            .ConfigureAwait(false);

        return plan;
    }

    public async Task<SegmentPlan?> LoadPlanAsync(ProjectWorkspace workspace, string chapterSourceFilePath, CancellationToken cancellationToken = default)
    {
        var safeChapterPath = ResolveChapterPath(workspace, chapterSourceFilePath);
        var planPath = GetPlanPath(workspace, safeChapterPath);

        if (!File.Exists(planPath))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(planPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        var plan = JsonConvert.DeserializeObject<SegmentPlan>(json, JsonSettings);

        if (plan is null)
        {
            return null;
        }

        var sourceText = NormalizeText(await File.ReadAllTextAsync(safeChapterPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false));
        return string.Equals(plan.ChapterSourceHash, ComputeHash(sourceText), StringComparison.Ordinal)
            ? plan
            : null;
    }

    public Task<string> MergeTranslatedSegmentsAsync(IReadOnlyList<string> translatedSegments, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(translatedSegments);

        cancellationToken.ThrowIfCancellationRequested();
        var merged = string.Join(Environment.NewLine + Environment.NewLine, translatedSegments.Select(NormalizeText).Where(text => !string.IsNullOrWhiteSpace(text)));
        return Task.FromResult(merged);
    }

    private static SegmentMetadata CreateSegment(string sourceText, IReadOnlyList<TextChunk> chunks, TextChunk chunk, int index, SegmentSettings settings)
    {
        var segmentText = sourceText.Substring(chunk.StartPosition, chunk.Length);

        return new SegmentMetadata
        {
            SegmentIndex = index,
            TokenCount = EstimateTokens(segmentText),
            CharacterCount = segmentText.Length,
            StartPosition = chunk.StartPosition,
            EndPosition = chunk.EndPosition,
            SourceTextHash = ComputeHash(segmentText),
            PreviewText = CreatePreview(segmentText),
            SourceText = segmentText,
            PreviousContext = settings.IncludeOverlapContext && index > 0
                ? CreateOverlapContext(sourceText.Substring(chunks[index - 1].StartPosition, chunks[index - 1].Length), settings.OverlapTokenLimit)
                : null
        };
    }

    private static IReadOnlyList<TextChunk> SplitText(string text, SegmentSettings settings)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var paragraphs = ParagraphRegex().Matches(text)
            .Select(match => new TextChunk(match.Index, match.Index + match.Length))
            .Where(chunk => !string.IsNullOrWhiteSpace(text.Substring(chunk.StartPosition, chunk.Length)))
            .ToList();

        var chunks = new List<TextChunk>();
        var currentStart = -1;
        var currentEnd = -1;
        var currentText = new StringBuilder();

        foreach (var paragraph in paragraphs)
        {
            var paragraphText = text.Substring(paragraph.StartPosition, paragraph.Length);

            if (EstimateTokens(paragraphText) > settings.MaximumTokens)
            {
                FlushCurrent(text, chunks, ref currentStart, ref currentEnd, currentText);
                chunks.AddRange(SplitLargeText(text, paragraph, settings));
                continue;
            }

            var candidateText = currentText.Length == 0
                ? paragraphText
                : currentText + Environment.NewLine + Environment.NewLine + paragraphText;

            if (currentText.Length > 0 && EstimateTokens(candidateText) > settings.TargetTokens)
            {
                FlushCurrent(text, chunks, ref currentStart, ref currentEnd, currentText);
            }

            if (currentText.Length == 0)
            {
                currentStart = paragraph.StartPosition;
            }

            currentEnd = paragraph.EndPosition;

            if (currentText.Length > 0)
            {
                currentText.AppendLine();
                currentText.AppendLine();
            }

            currentText.Append(paragraphText.Trim());
        }

        FlushCurrent(text, chunks, ref currentStart, ref currentEnd, currentText);
        return chunks;
    }

    private static void FlushCurrent(string sourceText, List<TextChunk> chunks, ref int currentStart, ref int currentEnd, StringBuilder currentText)
    {
        if (currentStart >= 0 && currentEnd > currentStart && !string.IsNullOrWhiteSpace(currentText.ToString()))
        {
            chunks.Add(new TextChunk(currentStart, currentEnd));
        }

        currentStart = -1;
        currentEnd = -1;
        currentText.Clear();
    }

    private static IReadOnlyList<TextChunk> SplitLargeText(string sourceText, TextChunk chunk, SegmentSettings settings)
    {
        var text = sourceText.Substring(chunk.StartPosition, chunk.Length);
        var sentenceChunks = SentenceRegex().Matches(text)
            .Select(match => new TextChunk(chunk.StartPosition + match.Index, chunk.StartPosition + match.Index + match.Length))
            .Where(sentence => !string.IsNullOrWhiteSpace(sourceText.Substring(sentence.StartPosition, sentence.Length)))
            .ToList();

        if (sentenceChunks.Count <= 1)
        {
            return ForcedSplit(sourceText, chunk, settings.MaximumTokens);
        }

        var chunks = new List<TextChunk>();
        var currentStart = -1;
        var currentEnd = -1;
        var currentText = new StringBuilder();

        foreach (var sentence in sentenceChunks)
        {
            var sentenceText = sourceText.Substring(sentence.StartPosition, sentence.Length).Trim();

            if (EstimateTokens(sentenceText) > settings.MaximumTokens)
            {
                FlushCurrent(sourceText, chunks, ref currentStart, ref currentEnd, currentText);
                chunks.AddRange(ForcedSplit(sourceText, sentence, settings.MaximumTokens));
                continue;
            }

            var candidateText = currentText.Length == 0 ? sentenceText : currentText + " " + sentenceText;

            if (currentText.Length > 0 && EstimateTokens(candidateText) > settings.TargetTokens)
            {
                FlushCurrent(sourceText, chunks, ref currentStart, ref currentEnd, currentText);
            }

            if (currentText.Length == 0)
            {
                currentStart = sentence.StartPosition;
            }

            currentEnd = sentence.EndPosition;

            if (currentText.Length > 0)
            {
                currentText.Append(' ');
            }

            currentText.Append(sentenceText);
        }

        FlushCurrent(sourceText, chunks, ref currentStart, ref currentEnd, currentText);
        return chunks;
    }

    private static IReadOnlyList<TextChunk> ForcedSplit(string sourceText, TextChunk chunk, int maximumTokens)
    {
        var maxCharacters = Math.Max(maximumTokens * 3, 1);
        var chunks = new List<TextChunk>();
        var cursor = chunk.StartPosition;

        while (cursor < chunk.EndPosition)
        {
            var end = Math.Min(cursor + maxCharacters, chunk.EndPosition);
            chunks.Add(new TextChunk(cursor, end));
            cursor = end;
        }

        return chunks;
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

    private static string NormalizeText(string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Trim();

        return normalized.Replace("\n", Environment.NewLine, StringComparison.Ordinal);
    }

    private static string CreatePreview(string text)
    {
        var preview = text.Replace(Environment.NewLine, " ", StringComparison.Ordinal).Trim();
        return preview.Length <= 160 ? preview : preview[..160];
    }

    private static string CreateOverlapContext(string text, int tokenLimit)
    {
        if (tokenLimit <= 0 || string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var maxCharacters = Math.Min(text.Length, tokenLimit * 4);
        return text[^maxCharacters..].Trim();
    }

    private static string ComputeHash(string text)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string ResolveChapterPath(ProjectWorkspace workspace, string chapterSourceFilePath)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        var chaptersRoot = Path.GetFullPath(Path.Combine(workspace.RootPath, "source", "chapters"));
        var fullPath = Path.GetFullPath(chapterSourceFilePath);

        if (!IsPathInsideDirectory(chaptersRoot, fullPath) || !File.Exists(fullPath))
        {
            throw new FileNotFoundException("Chapter source file was not found inside the project chapter folder.", chapterSourceFilePath);
        }

        return fullPath;
    }

    private static bool IsPathInsideDirectory(string rootPath, string candidatePath)
    {
        var normalizedRoot = Path.GetFullPath(rootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var normalizedCandidate = Path.GetFullPath(candidatePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        return string.Equals(normalizedRoot, normalizedCandidate, StringComparison.OrdinalIgnoreCase)
            || normalizedCandidate.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || normalizedCandidate.StartsWith(normalizedRoot + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static string GetPlanPath(ProjectWorkspace workspace, string chapterSourceFilePath)
    {
        var chapterNumber = Path.GetFileNameWithoutExtension(chapterSourceFilePath);
        return Path.Combine(workspace.RootPath, "work", "segments", $"chapter-{chapterNumber}.json");
    }

    private static void ValidateSettings(SegmentSettings settings)
    {
        if (settings.TargetTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(settings), "Target tokens must be greater than zero.");
        }

        if (settings.MaximumTokens < settings.TargetTokens)
        {
            throw new ArgumentOutOfRangeException(nameof(settings), "Maximum tokens must be greater than or equal to target tokens.");
        }
    }

    [GeneratedRegex("\\S+(?:[\\s\\S]*?)(?=(?:\\r?\\n){2,}|$)")]
    private static partial Regex ParagraphRegex();

    [GeneratedRegex("[^.!?。！？]+[.!?。！？]?", RegexOptions.Multiline)]
    private static partial Regex SentenceRegex();

    [GeneratedRegex("[\\p{L}\\p{N}_]+")]
    private static partial Regex WordRegex();

    private sealed record TextChunk(int StartPosition, int EndPosition)
    {
        public int Length => EndPosition - StartPosition;
    }
}
