using AITranslateStudio.Core.Dictionaries;

namespace AITranslateStudio.App.ViewModels;

public sealed class DictionaryEntryRowViewModel
{
    public DictionaryEntryRowViewModel(DictionaryEntry entry)
    {
        Entry = entry;
        Source = entry.Source;
        Target = entry.Target;
        Type = entry.Type.ToString();
        LockMode = entry.LockMode.ToString();
        Priority = entry.Priority.ToString();
        Enabled = entry.IsEnabled ? "Yes" : "No";
        Scope = entry.Scope.ToString();
        Note = entry.Note;
    }

    public DictionaryEntry Entry { get; }

    public string Source { get; }

    public string Target { get; }

    public string Type { get; }

    public string LockMode { get; }

    public string Priority { get; }

    public string Enabled { get; }

    public string Scope { get; }

    public string Note { get; }
}
