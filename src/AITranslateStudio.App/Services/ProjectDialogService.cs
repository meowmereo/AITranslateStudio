using AITranslateStudio.App.Dialogs;
using AITranslateStudio.Application.Projects;
using System.Windows;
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

    public void ShowError(string message, string title = "AI Translate Studio")
    {
        System.Windows.MessageBox.Show(
            System.Windows.Application.Current.MainWindow,
            message,
            title,
            System.Windows.MessageBoxButton.OK,
            System.Windows.MessageBoxImage.Error);
    }
}
