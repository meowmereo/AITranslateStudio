namespace AITranslateStudio.Core.Reviews;

public sealed record ReviewQualityCheckResult
{
    public int CheckedChapterCount { get; init; }

    public int IssueCount => Issues.Count;

    public IReadOnlyList<ReviewQualityIssue> Issues { get; init; } = [];

    public bool HasIssues => Issues.Count > 0;
}
