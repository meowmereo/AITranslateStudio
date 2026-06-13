using AITranslateStudio.Core.Glossary;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AITranslateStudio.App.ViewModels;

public sealed partial class CustomGlossaryEntryRowViewModel : ObservableObject
{
    public CustomGlossaryEntryRowViewModel(CustomGlossaryEntry entry)
    {
        Id = string.IsNullOrWhiteSpace(entry.Id) ? Guid.NewGuid().ToString("N") : entry.Id;
        RawText = entry.RawText;
        TargetText = entry.TargetText;
        Tag = entry.Tag;
    }

    public string Id { get; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private string _rawText;

    [ObservableProperty]
    private string _targetText;

    [ObservableProperty]
    private string _tag;

    public CustomGlossaryEntry ToEntry()
    {
        return new CustomGlossaryEntry
        {
            Id = Id,
            RawText = RawText.Trim(),
            TargetText = TargetText.Trim(),
            Tag = Tag.Trim()
        };
    }
}
