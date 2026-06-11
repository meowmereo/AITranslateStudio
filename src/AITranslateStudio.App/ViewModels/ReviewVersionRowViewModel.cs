using AITranslateStudio.Core.Reviews;

namespace AITranslateStudio.App.ViewModels;

public sealed class ReviewVersionRowViewModel
{
    public ReviewVersionRowViewModel(ReviewVersion version)
    {
        Version = version;
        Type = version.VersionType.ToString();
        Created = version.CreatedAtUtc.ToLocalTime().ToString("g");
        FilePath = version.FilePath;
        Author = version.Author;
        Notes = version.Notes;
    }

    public ReviewVersion Version { get; }

    public string Type { get; }

    public string Created { get; }

    public string FilePath { get; }

    public string Author { get; }

    public string Notes { get; }
}
