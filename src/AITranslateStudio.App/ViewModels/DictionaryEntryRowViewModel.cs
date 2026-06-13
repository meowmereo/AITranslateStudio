using AITranslateStudio.Core.Dictionaries;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AITranslateStudio.App.ViewModels;

public sealed partial class DictionaryEntryRowViewModel : ObservableObject
{
    public DictionaryEntryRowViewModel(DictionaryEntry entry)
    {
        Entry = entry;
        Source = entry.Source;
        Target = entry.Target;
        Type = entry.Type.ToString();
        LockMode = entry.LockMode.ToString();
        Priority = entry.Priority.ToString();
        IsEnabled = entry.IsEnabled;
        Scope = entry.Scope.ToString();
        Note = entry.Note;
    }

    public DictionaryEntry Entry { get; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private string _source;

    [ObservableProperty]
    private string _target;

    [ObservableProperty]
    private string _type;

    [ObservableProperty]
    private string _lockMode;

    [ObservableProperty]
    private string _priority;

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private string _scope;

    [ObservableProperty]
    private string _note;

    public DictionaryEntry ToEntry()
    {
        return new DictionaryEntry
        {
            Source = Source.Trim(),
            Target = Target.Trim(),
            Type = Enum.TryParse<DictionaryEntryType>(Type, out var type) ? type : DictionaryEntryType.GeneralTerm,
            LockMode = Enum.TryParse<DictionaryLockMode>(LockMode, out var lockMode) ? lockMode : DictionaryLockMode.Token,
            Priority = int.TryParse(Priority, out var priority) ? priority : 0,
            IsEnabled = IsEnabled,
            Scope = Enum.TryParse<DictionaryScope>(Scope, out var scope) ? scope : DictionaryScope.Project,
            Note = Note.Trim()
        };
    }
}
