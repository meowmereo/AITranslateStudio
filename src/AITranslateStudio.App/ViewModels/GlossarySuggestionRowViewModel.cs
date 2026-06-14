using AITranslateStudio.Core.Glossary;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AITranslateStudio.App.ViewModels;

public sealed partial class GlossarySuggestionRowViewModel : ObservableObject
{
    public GlossarySuggestionRowViewModel(GlossarySuggestion suggestion)
    {
        Suggestion = suggestion;
        SourceText = suggestion.SourceText;
        TargetText = suggestion.TargetText;
        Type = suggestion.Type.ToString();
        Strategy = suggestion.Strategy.ToString();
        Status = suggestion.Status.ToString();
        Confidence = suggestion.Confidence.ToString("0.00");
        OccurrenceCount = suggestion.OccurrenceCount.ToString("N0");
        Note = suggestion.Note ?? string.Empty;
        Tag = suggestion.Tag ?? string.Empty;
    }

    public GlossarySuggestion Suggestion { get; private set; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private string _sourceText;

    [ObservableProperty]
    private string _targetText;

    [ObservableProperty]
    private string _type;

    [ObservableProperty]
    private string _strategy;

    [ObservableProperty]
    private string _note;

    [ObservableProperty]
    private string _tag;

    public string OccurrenceCount { get; }

    public string Confidence { get; }

    public string Status { get; private set; }

    public GlossarySuggestion ToSuggestion()
    {
        return Suggestion with
        {
            SourceText = SourceText.Trim(),
            TargetText = TargetText.Trim(),
            Type = Enum.TryParse<GlossaryEntryType>(Type, out var type) ? type : GlossaryEntryType.Unknown,
            Strategy = Enum.TryParse<GlossaryStrategy>(Strategy, out var strategy) ? strategy : GlossaryStrategy.ReviewOnly,
            Note = Note.Trim(),
            Tag = Tag.Trim()
        };
    }

    public void SetStatus(GlossarySuggestionStatus status)
    {
        Suggestion = ToSuggestion() with { Status = status };
        Status = status.ToString();
        OnPropertyChanged(nameof(Status));
    }

    public void ReplaceSuggestion(GlossarySuggestion suggestion)
    {
        Suggestion = suggestion;
        SourceText = suggestion.SourceText;
        TargetText = suggestion.TargetText;
        Type = suggestion.Type.ToString();
        Strategy = suggestion.Strategy.ToString();
        Status = suggestion.Status.ToString();
        Note = suggestion.Note ?? string.Empty;
        Tag = suggestion.Tag ?? string.Empty;
        OnPropertyChanged(nameof(Status));
    }
}
