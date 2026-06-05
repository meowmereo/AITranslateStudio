using AITranslateStudio.Application.Importing;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Infrastructure.Importing;
using FluentAssertions;
using System.IO.Compression;
using System.Text;

namespace AITranslateStudio.Tests.Importing;

public sealed class FileSystemSourceImportServiceTests
{
    [Fact]
    public async Task ImportAsync_Should_ImportTxtAndNormalizeNewlines()
    {
        var root = CreateProjectRoot();
        var sourceFile = Path.Combine(Path.GetTempPath(), $"source-{Guid.NewGuid():N}.txt");
        await File.WriteAllTextAsync(sourceFile, "Line 1\r\nLine 2\rLine 3", new UTF8Encoding(false));

        try
        {
            var service = new FileSystemSourceImportService();
            var workspace = CreateWorkspace(root);

            var result = await service.ImportAsync(new ImportSourceRequest(workspace, [sourceFile]));

            result.ImportedCount.Should().Be(1);
            result.SkippedCount.Should().Be(0);
            var chapterPath = Path.Combine(root, "source", "chapters", "0001.txt");
            File.Exists(chapterPath).Should().BeTrue();
            (await File.ReadAllTextAsync(chapterPath)).Should().Be($"Line 1{Environment.NewLine}Line 2{Environment.NewLine}Line 3");
            Directory.EnumerateFiles(Path.Combine(root, "source", "original_import")).Should().ContainSingle();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            File.Delete(sourceFile);
        }
    }

    [Fact]
    public async Task ImportAsync_Should_ContinueChapterNumbering()
    {
        var root = CreateProjectRoot();
        var existingChapter = Path.Combine(root, "source", "chapters", "0001.txt");
        var sourceFile = Path.Combine(Path.GetTempPath(), $"source-{Guid.NewGuid():N}.md");
        await File.WriteAllTextAsync(existingChapter, "Existing");
        await File.WriteAllTextAsync(sourceFile, "# Chapter 2");

        try
        {
            var service = new FileSystemSourceImportService();
            var workspace = CreateWorkspace(root);

            var result = await service.ImportAsync(new ImportSourceRequest(workspace, [sourceFile]));

            result.ImportedChapters.Should().ContainSingle(chapter => chapter.ChapterNumber == 2);
            File.Exists(Path.Combine(root, "source", "chapters", "0002.txt")).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            File.Delete(sourceFile);
        }
    }

    [Fact]
    public async Task ImportAsync_Should_ImportSupportedZipEntriesAndSkipUnsupportedEntries()
    {
        var root = CreateProjectRoot();
        var archivePath = Path.Combine(Path.GetTempPath(), $"source-{Guid.NewGuid():N}.zip");

        using (var archive = ZipFile.Open(archivePath, ZipArchiveMode.Create))
        {
            var chapterEntry = archive.CreateEntry("chapter01.txt");
            await using (var stream = chapterEntry.Open())
            await using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                await writer.WriteAsync("Chapter from zip");
            }

            var skippedEntry = archive.CreateEntry("cover.png");
            await using var skippedStream = skippedEntry.Open();
            await skippedStream.WriteAsync(new byte[] { 1, 2, 3 });
        }

        try
        {
            var service = new FileSystemSourceImportService();
            var workspace = CreateWorkspace(root);

            var result = await service.ImportAsync(new ImportSourceRequest(workspace, [archivePath]));

            result.ImportedCount.Should().Be(1);
            result.SkippedCount.Should().Be(1);
            File.Exists(Path.Combine(root, "source", "chapters", "0001.txt")).Should().BeTrue();
            Directory.EnumerateFiles(Path.Combine(root, "source", "original_import"), "*.zip").Should().ContainSingle();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            File.Delete(archivePath);
        }
    }

    private static ProjectWorkspace CreateWorkspace(string root)
    {
        return new ProjectWorkspace(root, new ProjectMetadata { Title = "Import Test" });
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Import.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "source", "chapters"));
        Directory.CreateDirectory(Path.Combine(root, "source", "original_import"));
        return root;
    }
}
