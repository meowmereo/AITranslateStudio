using AITranslateStudio.Core.Reviews;

namespace AITranslateStudio.App.ViewModels;

public sealed class ReviewQualityIssueRowViewModel
{
    public ReviewQualityIssueRowViewModel(ReviewQualityIssue issue)
    {
        Issue = issue;
        Chapter = issue.ChapterNumber.ToString("0000");
        Location = $"L{issue.LineNumber}:C{issue.ColumnNumber}";
        Match = issue.MatchedText;
        Rule = issue.RuleName;
        Snippet = issue.Snippet;
    }

    public ReviewQualityIssue Issue { get; }

    public string Chapter { get; }

    public string Location { get; }

    public string Match { get; }

    public string Rule { get; }

    public string Snippet { get; }
}
