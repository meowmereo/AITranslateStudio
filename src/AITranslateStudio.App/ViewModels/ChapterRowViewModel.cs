using AITranslateStudio.Core.Chapters;
using CommunityToolkit.Mvvm.ComponentModel;
using System.IO;

namespace AITranslateStudio.App.ViewModels;

public sealed partial class ChapterRowViewModel : ObservableObject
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

    [ObservableProperty]
    private bool _isSelected;

    public string Number { get; }

    public string Title { get; }

    public string SourceFilePath { get; }

    public string SourceFileName { get; }

    public string CharacterCount { get; }

    public string Status { get; }
}
