using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Reviews;

namespace AITranslateStudio.Application.Reviews;

public sealed class ReviewQualityCheckService : IReviewQualityCheckService
{
    private readonly IReviewService _reviewService;
    private readonly IReadOnlyList<IReviewQualityRule> _rules;

    public ReviewQualityCheckService(IReviewService reviewService)
    {
        _reviewService = reviewService;
        _rules = [new ResidualChineseTextRule()];
    }

    public ReviewQualityCheckResult CheckText(int chapterNumber, string chapterTitle, string text)
    {
        var issues = _rules
            .SelectMany(rule => rule.Check(chapterNumber, chapterTitle, text))
            .OrderBy(issue => issue.ChapterNumber)
            .ThenBy(issue => issue.LineNumber)
            .ThenBy(issue => issue.ColumnNumber)
            .ToList();

        return new ReviewQualityCheckResult
        {
            CheckedChapterCount = 1,
            Issues = issues
        };
    }

    public async Task<ReviewQualityCheckResult> CheckChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default)
    {
        var chapter = await _reviewService.LoadReviewChapterAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false)
            ?? throw new FileNotFoundException("Review chapter was not found.", chapterNumber.ToString("0000"));
        var text = await _reviewService.LoadDraftTextAsync(workspace, chapterNumber, cancellationToken).ConfigureAwait(false);
        return CheckText(chapter.ChapterNumber, chapter.Title, text);
    }

    public async Task<ReviewQualityCheckResult> CheckAllAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        var chapters = await _reviewService.LoadReviewQueueAsync(workspace, cancellationToken).ConfigureAwait(false);
        var issues = new List<ReviewQualityIssue>();
        var checkedCount = 0;

        foreach (var chapter in chapters.Where(chapter => chapter.Status is ReviewChapterStatus.Translated or ReviewChapterStatus.Reviewing or ReviewChapterStatus.Approved))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var text = await _reviewService.LoadDraftTextAsync(workspace, chapter.ChapterNumber, cancellationToken).ConfigureAwait(false);
            issues.AddRange(CheckText(chapter.ChapterNumber, chapter.Title, text).Issues);
            checkedCount++;
        }

        return new ReviewQualityCheckResult
        {
            CheckedChapterCount = checkedCount,
            Issues = issues
                .OrderBy(issue => issue.ChapterNumber)
                .ThenBy(issue => issue.LineNumber)
                .ThenBy(issue => issue.ColumnNumber)
                .ToList()
        };
    }

    private interface IReviewQualityRule
    {
        IReadOnlyList<ReviewQualityIssue> Check(int chapterNumber, string chapterTitle, string text);
    }

    private sealed class ResidualChineseTextRule : IReviewQualityRule
    {
        private const string RuleId = "residual-chinese";

        private const string RuleName = "Residual Chinese text";

        public IReadOnlyList<ReviewQualityIssue> Check(int chapterNumber, string chapterTitle, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return [];
            }

            var issues = new List<ReviewQualityIssue>();
            var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
            var lines = normalized.Split('\n');

            for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                var line = lines[lineIndex];
                var runStart = -1;

                for (var index = 0; index < line.Length; index++)
                {
                    if (IsChineseSourceCharacter(line[index]))
                    {
                        runStart = runStart < 0 ? index : runStart;
                        continue;
                    }

                    AddRunIfNeeded(chapterNumber, chapterTitle, line, lineIndex, runStart, index, issues);
                    runStart = -1;
                }

                AddRunIfNeeded(chapterNumber, chapterTitle, line, lineIndex, runStart, line.Length, issues);
            }

            return issues;
        }

        private static void AddRunIfNeeded(int chapterNumber, string chapterTitle, string line, int lineIndex, int runStart, int runEnd, List<ReviewQualityIssue> issues)
        {
            if (runStart < 0 || runEnd <= runStart)
            {
                return;
            }

            var matched = line[runStart..runEnd];
            issues.Add(new ReviewQualityIssue
            {
                ChapterNumber = chapterNumber,
                ChapterTitle = chapterTitle,
                RuleId = RuleId,
                RuleName = RuleName,
                LineNumber = lineIndex + 1,
                ColumnNumber = runStart + 1,
                MatchedText = matched,
                Snippet = BuildSnippet(line, runStart, runEnd)
            });
        }

        private static string BuildSnippet(string line, int start, int end)
        {
            const int context = 24;
            var snippetStart = Math.Max(0, start - context);
            var snippetEnd = Math.Min(line.Length, end + context);
            return line[snippetStart..snippetEnd].Trim();
        }

        private static bool IsChineseSourceCharacter(char value)
        {
            return value is >= '\u3400' and <= '\u4DBF'
                or >= '\u4E00' and <= '\u9FFF'
                or >= '\uF900' and <= '\uFAFF'
                or >= '\u3000' and <= '\u303F'
                or >= '\uFF00' and <= '\uFFEF';
        }
    }
}
