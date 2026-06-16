using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Providers;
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

    ProviderProfileDialogResult? ShowProviderProfileDialog(IReadOnlyList<ProviderCatalog> catalogs, ProviderProfileDialogResult initialValue);

    ProviderKeyDialogResult? ShowProviderKeyDialog(string providerId, string profileName);

    string? ShowOpenDictionaryImportDialog();

    string? ShowSaveDictionaryExportDialog();

    string? ShowOpenGlossaryImportDialog();

    string? ShowSaveGlossaryExportDialog(string defaultFileName);

    string? ShowSelectExportFolderDialog();

    string? ShowOpenCoverImageDialog();

    string? ShowTextInput(string title, string label, string initialValue, bool isMultiline = false);

    void ShowError(string message, string title = "AI Translate Studio");

    void ShowInfo(string message, string title = "AI Translate Studio");

    bool ShowConfirmation(string message, string title = "AI Translate Studio");
}
