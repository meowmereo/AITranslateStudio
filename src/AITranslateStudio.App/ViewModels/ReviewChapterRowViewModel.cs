using AITranslateStudio.Core.Reviews;

namespace AITranslateStudio.App.ViewModels;

public sealed class ReviewChapterRowViewModel
{
    public ReviewChapterRowViewModel(ReviewChapter chapter)
    {
        Chapter = chapter;
        Number = chapter.ChapterNumber.ToString("0000");
        Title = chapter.Title;
        DisplayName = $"{Number} - {Title}";
        Status = chapter.Status.ToString();
        WordCount = chapter.WordCount.ToString("N0");
        LastModified = chapter.UpdatedAtUtc.ToLocalTime().ToString("g");
        Locked = chapter.IsApprovedLocked ? "Yes" : "No";
    }

    public ReviewChapter Chapter { get; }

    public string Number { get; }

    public string Title { get; }

    public string DisplayName { get; }

    public string Status { get; }

    public string WordCount { get; }

    public string LastModified { get; }

    public string Locked { get; }
}
