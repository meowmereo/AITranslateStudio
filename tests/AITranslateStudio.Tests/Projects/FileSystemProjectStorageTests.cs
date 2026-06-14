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

    [Fact]
    public async Task OpenAsync_Should_RepairMissingProjectInfrastructureWithoutOverwritingDictionaries()
    {
        var root = CreateTempDirectory();
        var storage = new FileSystemProjectStorage();

        try
        {
            var created = await storage.CreateAsync(new CreateProjectRequest
            {
                ParentDirectory = root,
                Title = "Repair Test"
            });

            var dictionaryPath = Path.Combine(created.RootPath, "dictionaries", "names.tsv");
            await File.WriteAllTextAsync(dictionaryPath, "source\ttarget\n凌峰\tLang Phong\n");
            Directory.Delete(Path.Combine(created.RootPath, "exports"), recursive: true);
            Directory.Delete(Path.Combine(created.RootPath, "reviews"), recursive: true);
            File.Delete(Path.Combine(created.RootPath, "project.db"));

            var opened = await storage.OpenAsync(created.RootPath);

            opened.Metadata.Id.Should().Be(created.Metadata.Id);
            Directory.Exists(Path.Combine(created.RootPath, "exports", "epub")).Should().BeTrue();
            Directory.Exists(Path.Combine(created.RootPath, "reviews", "patches")).Should().BeTrue();
            File.Exists(Path.Combine(created.RootPath, "project.db")).Should().BeTrue();
            (await File.ReadAllTextAsync(dictionaryPath)).Should().Contain("凌峰\tLang Phong");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SaveAsync_Should_PersistUpdatedMetadata()
    {
        var root = CreateTempDirectory();
        var storage = new FileSystemProjectStorage();

        try
        {
            var created = await storage.CreateAsync(new CreateProjectRequest
            {
                ParentDirectory = root,
                Title = "Before",
                Author = "Old Author"
            });

            var updated = created with
            {
                Metadata = created.Metadata with
                {
                    Title = "After",
                    Author = "New Author",
                    SourceLanguage = "ja-JP",
                    TargetLanguage = "en-US",
                    Description = "Updated description"
                }
            };

            await storage.SaveAsync(updated);
            var opened = await storage.OpenAsync(created.RootPath);

            opened.Metadata.Id.Should().Be(created.Metadata.Id);
            opened.Metadata.Title.Should().Be("After");
            opened.Metadata.Author.Should().Be("New Author");
            opened.Metadata.SourceLanguage.Should().Be("ja-JP");
            opened.Metadata.TargetLanguage.Should().Be("en-US");
            opened.Metadata.Description.Should().Be("Updated description");
            opened.Metadata.LastModifiedAtUtc.Should().BeAfter(created.Metadata.LastModifiedAtUtc);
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
