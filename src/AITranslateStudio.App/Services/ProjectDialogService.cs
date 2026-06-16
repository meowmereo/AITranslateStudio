using AITranslateStudio.App.Dialogs;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Core.Projects;
using Forms = System.Windows.Forms;

namespace AITranslateStudio.App.Services;

internal sealed class ProjectDialogService : IProjectDialogService
{
    public CreateProjectRequest? ShowCreateProjectDialog()
    {
        var dialog = new NewProjectDialog
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        return dialog.ShowDialog() == true ? dialog.Request : null;
    }

    public ProjectMetadata? ShowProjectPropertiesDialog(ProjectMetadata metadata)
    {
        var dialog = new ProjectPropertiesDialog(metadata)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        return dialog.ShowDialog() == true ? dialog.Metadata : null;
    }

    public string? ShowOpenProjectDialog()
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = "Select a .ntproj project folder",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        return dialog.ShowDialog() == Forms.DialogResult.OK ? dialog.SelectedPath : null;
    }

    public IReadOnlyList<string> ShowImportSourceFilesDialog()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Import source files",
            Filter = "Supported source files|*.txt;*.md;*.markdown;*.docx;*.epub;*.zip;*.7z|Text files|*.txt|Markdown files|*.md;*.markdown|Word documents|*.docx|EPUB files|*.epub|Archives|*.zip;*.7z|All files|*.*",
            Multiselect = true,
            CheckFileExists = true
        };

        return dialog.ShowDialog(System.Windows.Application.Current.MainWindow) == true
            ? dialog.FileNames
            : [];
    }

    public string? ShowImportSourceFolderDialog()
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = "Select a folder containing source files",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        return dialog.ShowDialog() == Forms.DialogResult.OK ? dialog.SelectedPath : null;
    }

    public string? ShowOpenProviderProfileConfigDialog()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Import provider profile config",
            Filter = "Provider profile config|*.json;*.md;*.json.md|All files|*.*",
            Multiselect = false,
            CheckFileExists = true
        };

        return dialog.ShowDialog(System.Windows.Application.Current.MainWindow) == true
            ? dialog.FileName
            : null;
    }

    public ProviderProfileDialogResult? ShowProviderProfileDialog(IReadOnlyList<ProviderCatalog> catalogs, ProviderProfileDialogResult initialValue)
    {
        var dialog = new ProviderProfileDialog(catalogs, initialValue)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        return dialog.ShowDialog() == true ? dialog.Result : null;
    }

    public ProviderKeyDialogResult? ShowProviderKeyDialog(string providerId, string profileName)
    {
        var dialog = new ProviderKeyDialog(providerId, profileName)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        return dialog.ShowDialog() == true ? dialog.Result : null;
    }

    public string? ShowOpenDictionaryImportDialog()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Import dictionary",
            Filter = "Dictionary TSV|*.tsv|All files|*.*",
            Multiselect = false,
            CheckFileExists = true
        };

        return dialog.ShowDialog(System.Windows.Application.Current.MainWindow) == true
            ? dialog.FileName
            : null;
    }

    public string? ShowSaveDictionaryExportDialog()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Export dictionary",
            Filter = "Dictionary TSV|*.tsv|All files|*.*",
            FileName = "dictionary.tsv",
            OverwritePrompt = true
        };

        return dialog.ShowDialog(System.Windows.Application.Current.MainWindow) == true
            ? dialog.FileName
            : null;
    }

    public string? ShowOpenGlossaryImportDialog()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Import glossary",
            Filter = "Glossary files|*.json;*.tsv|JSON glossary|*.json|TSV glossary|*.tsv|All files|*.*",
            Multiselect = false,
            CheckFileExists = true
        };

        return dialog.ShowDialog(System.Windows.Application.Current.MainWindow) == true
            ? dialog.FileName
            : null;
    }

    public string? ShowSaveGlossaryExportDialog(string defaultFileName)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Export glossary",
            Filter = "JSON glossary|*.json|TSV glossary|*.tsv|All files|*.*",
            FileName = defaultFileName,
            OverwritePrompt = true
        };

        return dialog.ShowDialog(System.Windows.Application.Current.MainWindow) == true
            ? dialog.FileName
            : null;
    }

    public string? ShowSelectExportFolderDialog()
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = "Select export folder",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true
        };

        return dialog.ShowDialog() == Forms.DialogResult.OK ? dialog.SelectedPath : null;
    }

    public string? ShowOpenCoverImageDialog()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Select EPUB cover image",
            Filter = "Cover image|*.jpg;*.jpeg;*.png|JPEG image|*.jpg;*.jpeg|PNG image|*.png|All files|*.*",
            Multiselect = false,
            CheckFileExists = true
        };

        return dialog.ShowDialog(System.Windows.Application.Current.MainWindow) == true
            ? dialog.FileName
            : null;
    }

    public string? ShowTextInput(string title, string label, string initialValue, bool isMultiline = false)
    {
        var dialog = new TextInputDialog(title, label, initialValue, isMultiline)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        return dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Value)
            ? dialog.Value
            : null;
    }

    public void ShowError(string message, string title = "AI Translate Studio")
    {
        AppMessageDialog.Show(System.Windows.Application.Current.MainWindow, title, message, AppMessageDialogKind.Error);
    }

    public void ShowInfo(string message, string title = "AI Translate Studio")
    {
        AppMessageDialog.Show(System.Windows.Application.Current.MainWindow, title, message, AppMessageDialogKind.Info);
    }

    public bool ShowConfirmation(string message, string title = "AI Translate Studio")
    {
        return AppMessageDialog.Confirm(System.Windows.Application.Current.MainWindow, title, message);
    }
}
