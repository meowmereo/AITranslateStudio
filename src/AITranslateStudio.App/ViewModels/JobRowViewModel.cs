using AITranslateStudio.Core.Jobs;

namespace AITranslateStudio.App.ViewModels;

public sealed class JobRowViewModel
{
    public JobRowViewModel(TranslationJob job)
    {
        Id = job.Id;
        DisplayId = job.Id.ToString("N")[..8];
        Type = job.ChapterCount > 1 ? $"{job.JobType} ({job.ChapterCount} chapters)" : job.JobType.ToString();
        Status = job.Status.ToString();
        Progress = $"{job.CompletedSegments}/{job.TotalSegments}";
        Provider = job.ProviderProfile.Name;
        LastError = job.LastErrorMessage ?? string.Empty;
    }

    public Guid Id { get; }

    public string DisplayId { get; }

    public string Type { get; }

    public string Status { get; }

    public string Progress { get; }

    public string Provider { get; }

    public string LastError { get; }
}
