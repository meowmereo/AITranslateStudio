using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Projects;

namespace AITranslateStudio.App.Services;

public interface IProjectDialogService
{
    CreateProjectRequest? ShowCreateProjectDialog();

    ProjectMetadata? ShowProjectPropertiesDialog(ProjectMetadata metadata);

    string? ShowOpenProjectDialog();

    IReadOnlyList<string> ShowImportSourceFilesDialog();

    string? ShowImportSourceFolderDialog();

    string? ShowOpenProviderProfileConfigDialog();

    string? ShowOpenDictionaryImportDialog();

    string? ShowSaveDictionaryExportDialog();

    string? ShowTextInput(string title, string label, string initialValue);

    void ShowError(string message, string title = "AI Translate Studio");

    void ShowInfo(string message, string title = "AI Translate Studio");
}
