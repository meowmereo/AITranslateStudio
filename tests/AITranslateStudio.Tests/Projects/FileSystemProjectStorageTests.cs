using AITranslateStudio.Application.Projects;
using AITranslateStudio.Infrastructure.Projects;
using FluentAssertions;

namespace AITranslateStudio.Tests.Projects;

public sealed class FileSystemProjectStorageTests
{
    [Fact]
    public async Task CreateAsync_Should_CreatePortableProjectWorkspace()
    {
        var root = CreateTempDirectory();
        var storage = new FileSystemProjectStorage();

        try
        {
            var workspace = await storage.CreateAsync(new CreateProjectRequest
            {
                ParentDirectory = root,
                Title = "My Novel",
                Author = "Author",
                SourceLanguage = "zh-CN",
                TargetLanguage = "vi-VN"
            });

            workspace.RootPath.Should().EndWith("My Novel.ntproj");
            File.Exists(Path.Combine(workspace.RootPath, "project.json")).Should().BeTrue();
            File.Exists(Path.Combine(workspace.RootPath, "project.db")).Should().BeTrue();
            Directory.Exists(Path.Combine(workspace.RootPath, "source", "chapters")).Should().BeTrue();
            Directory.Exists(Path.Combine(workspace.RootPath, "translations", "final")).Should().BeTrue();
            Directory.Exists(Path.Combine(workspace.RootPath, "exports", "epub")).Should().BeTrue();
            File.Exists(Path.Combine(workspace.RootPath, "dictionaries", "names.tsv")).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task OpenAsync_Should_LoadProjectMetadata()
    {
        var root = CreateTempDirectory();
        var storage = new FileSystemProjectStorage();

        try
        {
            var created = await storage.CreateAsync(new CreateProjectRequest
            {
                ParentDirectory = root,
                Title = "Open Test",
                Author = "Writer"
            });

            var opened = await storage.OpenAsync(created.RootPath);

            opened.Metadata.Id.Should().Be(created.Metadata.Id);
            opened.Metadata.Title.Should().Be("Open Test");
            opened.Metadata.Author.Should().Be("Writer");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
