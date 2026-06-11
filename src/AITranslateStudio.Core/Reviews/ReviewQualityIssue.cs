namespace AITranslateStudio.Core.Reviews;

public sealed record ReviewQualityIssue
{
    public int ChapterNumber { get; init; }

    public string ChapterTitle { get; init; } = string.Empty;

    public string RuleId { get; init; } = string.Empty;

    public string RuleName { get; init; } = string.Empty;

    public int LineNumber { get; init; }

    public int ColumnNumber { get; init; }

    public string MatchedText { get; init; } = string.Empty;

    public string Snippet { get; init; } = string.Empty;
}
