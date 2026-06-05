namespace AITranslateStudio.Application.Projects;

public interface IProjectStorage
{
    Task<ProjectWorkspace> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default);

    Task<ProjectWorkspace> OpenAsync(string projectPath, CancellationToken cancellationToken = default);

    Task SaveAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);
}
