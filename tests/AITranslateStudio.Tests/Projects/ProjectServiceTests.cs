using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core.Projects;
using FluentAssertions;

namespace AITranslateStudio.Tests.Projects;

public sealed class ProjectServiceTests
{
    [Fact]
    public async Task OpenAsync_Should_AddProjectToRecentProjects()
    {
        var settingsService = new InMemorySettingsService();
        var storage = new InMemoryProjectStorage();
        var service = new ProjectService(storage, settingsService);

        await service.OpenAsync("C:\\Projects\\Novel.ntproj");

        settingsService.Settings.RecentProjects.Should().ContainSingle();
        settingsService.Settings.RecentProjects[0].Path.Should().Be("C:\\Projects\\Novel.ntproj");
        settingsService.Settings.RecentProjects[0].Title.Should().Be("Novel");
    }

    [Fact]
    public async Task OpenAsync_Should_MoveExistingRecentProjectToTop()
    {
        var settingsService = new InMemorySettingsService
        {
            Settings = new AppSettings
            {
                RecentProjects =
                [
                    new RecentProjectInfo { Title = "First", Path = "C:\\Projects\\First.ntproj" },
                    new RecentProjectInfo { Title = "Second", Path = "C:\\Projects\\Second.ntproj" }
                ]
            }
        };
        var storage = new InMemoryProjectStorage();
        var service = new ProjectService(storage, settingsService);

        await service.OpenAsync("C:\\Projects\\Second.ntproj");

        settingsService.Settings.RecentProjects.Should().HaveCount(2);
        settingsService.Settings.RecentProjects[0].Path.Should().Be("C:\\Projects\\Second.ntproj");
        settingsService.Settings.RecentProjects[1].Path.Should().Be("C:\\Projects\\First.ntproj");
    }

    private sealed class InMemoryProjectStorage : IProjectStorage
    {
        public Task<ProjectWorkspace> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
        {
            var workspace = new ProjectWorkspace(
                Path.Combine(request.ParentDirectory, request.Title + ".ntproj"),
                new ProjectMetadata { Title = request.Title });

            return Task.FromResult(workspace);
        }

        public Task<ProjectWorkspace> OpenAsync(string projectPath, CancellationToken cancellationToken = default)
        {
            var title = Path.GetFileNameWithoutExtension(projectPath);
            var workspace = new ProjectWorkspace(
                projectPath,
                new ProjectMetadata { Title = title });

            return Task.FromResult(workspace);
        }

        public Task SaveAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class InMemorySettingsService : IAppSettingsService
    {
        public AppSettings Settings { get; set; } = new();

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Settings);
        }

        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            Settings = settings;
            return Task.CompletedTask;
        }

        public Task ResetAsync(CancellationToken cancellationToken = default)
        {
            Settings = new AppSettings();
            return Task.CompletedTask;
        }
    }
}
