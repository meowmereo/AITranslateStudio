using AITranslateStudio.Core.Chapters;
using System.IO;

namespace AITranslateStudio.App.ViewModels;

public sealed class ChapterRowViewModel
{
    public ChapterRowViewModel(ChapterMetadata metadata)
    {
        Number = metadata.ChapterNumber.ToString("0000");
        Title = metadata.Title;
        SourceFilePath = metadata.SourceFilePath;
        SourceFileName = Path.GetFileName(metadata.SourceFilePath);
        CharacterCount = metadata.CharacterCount.ToString("N0");
        Status = metadata.Status.ToString();
    }

    public string Number { get; }

    public string Title { get; }

    public string SourceFilePath { get; }

    public string SourceFileName { get; }

    public string CharacterCount { get; }

    public string Status { get; }
}
