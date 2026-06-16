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
        Type = entry.Type;
        Strategy = entry.Strategy;
        Enabled = entry.Enabled;
        Priority = entry.Priority;
        OccurrenceCount = entry.OccurrenceCount;
        Note = entry.Note;
        CreatedFromSuggestionId = entry.CreatedFromSuggestionId;
        SampleContexts = entry.SampleContexts;
    }

    public string Id { get; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private string _libraryStatus = "Ready";

    [ObservableProperty]
    private bool _hasLibraryWarning;

    [ObservableProperty]
    private string _rawText;

    [ObservableProperty]
    private string _targetText;

    [ObservableProperty]
    private string _tag;

    [ObservableProperty]
    private GlossaryEntryType _type;

    [ObservableProperty]
    private GlossaryStrategy _strategy;

    [ObservableProperty]
    private bool _enabled;

    [ObservableProperty]
    private int _priority;

    public int OccurrenceCount { get; }

    public string? Note { get; }

    public string? CreatedFromSuggestionId { get; }

    public IReadOnlyList<string> SampleContexts { get; }

    public string TypeText => Type.ToString();

    public string StrategyText => Strategy.ToString();

    partial void OnTypeChanged(GlossaryEntryType value)
    {
        OnPropertyChanged(nameof(TypeText));
    }

    partial void OnStrategyChanged(GlossaryStrategy value)
    {
        OnPropertyChanged(nameof(StrategyText));
    }

    public CustomGlossaryEntry ToEntry()
    {
        return new CustomGlossaryEntry
        {
            Id = Id,
            RawText = RawText.Trim(),
            TargetText = TargetText.Trim(),
            Tag = Tag.Trim(),
            Type = Type,
            Strategy = Strategy,
            Enabled = Enabled,
            Priority = Priority,
            OccurrenceCount = OccurrenceCount,
            Note = Note,
            CreatedFromSuggestionId = CreatedFromSuggestionId,
            SampleContexts = SampleContexts
        };
    }

    public void SetLibraryStatus(string status, bool hasWarning)
    {
        LibraryStatus = status;
        HasLibraryWarning = hasWarning;
    }
}
