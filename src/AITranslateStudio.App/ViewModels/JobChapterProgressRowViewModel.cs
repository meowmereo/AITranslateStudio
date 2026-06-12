using AITranslateStudio.Core.Jobs;
using System.IO;

namespace AITranslateStudio.App.ViewModels;

public sealed class JobChapterProgressRowViewModel
{
    public JobChapterProgressRowViewModel(string chapterPath, IReadOnlyCollection<TranslationJobItem> items)
    {
        Chapter = Path.GetFileNameWithoutExtension(chapterPath);
        SourceFileName = Path.GetFileName(chapterPath);
        TotalSegments = items.Count;
        CompletedSegments = items.Count(item => item.Status == TranslationJobItemStatus.Completed);
        FailedSegments = items.Count(item => item.Status == TranslationJobItemStatus.Failed);
        Progress = $"{CompletedSegments}/{TotalSegments}";
        Status = TotalSegments == 0
            ? "Pending"
            : FailedSegments > 0
                ? "Failed"
                : CompletedSegments == TotalSegments
                    ? "Completed"
                    : CompletedSegments > 0
                        ? "In Progress"
                        : "Pending";
    }

    public string Chapter { get; }

    public string SourceFileName { get; }

    public int TotalSegments { get; }

    public int CompletedSegments { get; }

    public int FailedSegments { get; }

    public string Progress { get; }

    public string Status { get; }
}
