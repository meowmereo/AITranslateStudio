using AITranslateStudio.Core.Jobs;
using System.IO;

namespace AITranslateStudio.App.ViewModels;

public sealed class JobItemRowViewModel
{
    public JobItemRowViewModel(TranslationJobItem item)
    {
        Id = item.Id;
        Chapter = Path.GetFileNameWithoutExtension(item.ChapterSourceFilePath);
        SourceFileName = Path.GetFileName(item.ChapterSourceFilePath);
        Segment = item.SegmentIndex.ToString("0000");
        Status = item.Status.ToString();
        RetryCount = item.RetryCount.ToString("N0");
        OutputPath = item.OutputPath ?? string.Empty;
        Output = !string.IsNullOrWhiteSpace(item.OutputPath) && File.Exists(item.OutputPath) ? "Ready" : string.Empty;
        Error = item.ErrorMessage ?? string.Empty;
    }

    public Guid Id { get; }

    public string Chapter { get; }

    public string SourceFileName { get; }

    public string Segment { get; }

    public string Status { get; }

    public string RetryCount { get; }

    public string Output { get; }

    public string OutputPath { get; }

    public string Error { get; }
}
