using AITranslateStudio.Application.Settings;

namespace AITranslateStudio.Application.Projects;

public sealed class ProjectService : IProjectService
{
    private const int MaxRecentProjects = 10;

    private readonly IProjectStorage _projectStorage;
    private readonly IAppSettingsService _settingsService;

    public ProjectService(IProjectStorage projectStorage, IAppSettingsService settingsService)
    {
        _projectStorage = projectStorage;
        _settingsService = settingsService;
    }

    public async Task<ProjectWorkspace> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        var workspace = await _projectStorage.CreateAsync(request, cancellationToken).ConfigureAwait(false);
        await AddRecentProjectAsync(workspace, cancellationToken).ConfigureAwait(false);
        return workspace;
    }

    public async Task<ProjectWorkspace> OpenAsync(string projectPath, CancellationToken cancellationToken = default)
    {
        var workspace = await _projectStorage.OpenAsync(projectPath, cancellationToken).ConfigureAwait(false);
        await AddRecentProjectAsync(workspace, cancellationToken).ConfigureAwait(false);
        return workspace;
    }

    public async Task SaveAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        await _projectStorage.SaveAsync(workspace, cancellationToken).ConfigureAwait(false);
        await AddRecentProjectAsync(workspace, cancellationToken).ConfigureAwait(false);
    }

    private async Task AddRecentProjectAsync(ProjectWorkspace workspace, CancellationToken cancellationToken)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var recentProject = new RecentProjectInfo
        {
            Title = workspace.Metadata.Title,
            Path = workspace.RootPath,
            LastOpenedAtUtc = DateTimeOffset.UtcNow
        };

        var recentProjects = settings.RecentProjects
            .Where(project => !string.Equals(project.Path, workspace.RootPath, StringComparison.OrdinalIgnoreCase))
            .Prepend(recentProject)
            .Take(MaxRecentProjects)
            .ToList();

        await _settingsService.SaveAsync(settings with { RecentProjects = recentProjects }, cancellationToken).ConfigureAwait(false);
    }
}
