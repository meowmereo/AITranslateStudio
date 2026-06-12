using AITranslateStudio.Core.Glossary;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AITranslateStudio.App.ViewModels;

public sealed partial class CustomGlossaryRowViewModel : ObservableObject
{
    public CustomGlossaryRowViewModel(CustomGlossary glossary)
    {
        Glossary = glossary;
    }

    public CustomGlossary Glossary { get; private set; }

    public string Id => Glossary.Id;

    public string Name => Glossary.Name;

    public string EntryCount => Glossary.Entries.Count.ToString("N0");

    public string DisplayName => $"{Name} ({EntryCount})";

    [ObservableProperty]
    private bool _isSelected;

    public void Replace(CustomGlossary glossary)
    {
        Glossary = glossary;
        OnPropertyChanged(nameof(Id));
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(EntryCount));
        OnPropertyChanged(nameof(DisplayName));
    }
}
