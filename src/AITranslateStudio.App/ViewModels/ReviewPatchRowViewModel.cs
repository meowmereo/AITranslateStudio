using AITranslateStudio.Core.Reviews;

namespace AITranslateStudio.App.ViewModels;

public sealed class ReviewPatchRowViewModel
{
    public ReviewPatchRowViewModel(ReviewPatch patch)
    {
        Patch = patch;
        Id = patch.Id;
        Segment = patch.SegmentIndex?.ToString("000") ?? "-";
        Status = patch.Status.ToString();
        Find = patch.Find;
        Replace = patch.Replace;
        Reason = patch.Reason;
    }

    public ReviewPatch Patch { get; }

    public Guid Id { get; }

    public string Segment { get; }

    public string Status { get; }

    public string Find { get; }

    public string Replace { get; }

    public string Reason { get; }
}
