using AITranslateStudio.Application.Projects;

namespace AITranslateStudio.App.Services;

public interface IProjectDialogService
{
    CreateProjectRequest? ShowCreateProjectDialog();

    string? ShowOpenProjectDialog();

    void ShowError(string message, string title = "AI Translate Studio");
}
