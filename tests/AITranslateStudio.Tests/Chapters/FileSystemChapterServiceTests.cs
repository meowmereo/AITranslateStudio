using AITranslateStudio.Application.Chapters;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Infrastructure.Chapters;
using FluentAssertions;

namespace AITranslateStudio.Tests.Chapters;

public sealed class FileSystemChapterServiceTests
{
    [Fact]
    public async Task LoadCatalogAsync_Should_OrderChaptersByFilenameNumber()
    {
        var root = CreateProjectRoot();
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0002.txt"), "Chapter 2\nText");
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"), "Chapter 1\nText");

        try
        {
            var service = new FileSystemChapterService();

            var catalog = await service.LoadCatalogAsync(CreateWorkspace(root));

            catalog.Chapters.Select(chapter => chapter.ChapterNumber).Should().Equal(1, 2);
            catalog.Chapters[0].Title.Should().Be("Chapter 1");
            catalog.Chapters[1].Title.Should().Be("Chapter 2");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadCatalogAsync_Should_ReportDuplicateAndMissingNumbers()
    {
        var root = CreateProjectRoot();
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"), "Chapter 1");
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0001-copy.txt"), "Chapter 1 copy");
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0003.txt"), "Chapter 3");

        try
        {
            var service = new FileSystemChapterService();

            var catalog = await service.LoadCatalogAsync(CreateWorkspace(root));

            catalog.Warnings.Should().Contain(warning => warning.Type == ChapterWarningType.DuplicateChapterNumber);
            catalog.Warnings.Should().Contain(warning => warning.Type == ChapterWarningType.MissingChapterNumber);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadCatalogAsync_Should_ReportUnnumberedAndEmptyFiles()
    {
        var root = CreateProjectRoot();
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "prologue.txt"), "Prologue");
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"), string.Empty);

        try
        {
            var service = new FileSystemChapterService();

            var catalog = await service.LoadCatalogAsync(CreateWorkspace(root));

            catalog.Chapters.Should().ContainSingle(chapter => chapter.Title == "Prologue");
            catalog.Warnings.Should().Contain(warning => warning.Type == ChapterWarningType.UnnumberedChapter);
            catalog.Warnings.Should().Contain(warning => warning.Type == ChapterWarningType.EmptySourceFile);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static ProjectWorkspace CreateWorkspace(string root)
    {
        return new ProjectWorkspace(root, new ProjectMetadata { Title = "Chapter Test" });
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Chapters.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "source", "chapters"));
        return root;
    }
}
