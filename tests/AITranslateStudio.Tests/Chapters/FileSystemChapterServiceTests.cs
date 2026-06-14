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

    [Theory]
    [InlineData("Chương 1\nA\nChương 2\nB")]
    [InlineData("Chapter 1\nA\nChapter 2\nB")]
    [InlineData("第1章\nA\n第2章\nB")]
    public async Task LoadCatalogAsync_Should_ReportMergedChapterCandidates(string mergedText)
    {
        var root = CreateProjectRoot();
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"), mergedText);

        try
        {
            var service = new FileSystemChapterService();

            var catalog = await service.LoadCatalogAsync(CreateWorkspace(root));

            catalog.Warnings.Should().Contain(warning => warning.Type == ChapterWarningType.MergedChapterCandidate);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SplitMergedChapterAsync_Should_CreateSeparateChapterFilesAndBackupOriginal()
    {
        var root = CreateProjectRoot();
        var sourcePath = Path.Combine(root, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(sourcePath, "Chapter 1\nA\nChapter 2\nB");

        try
        {
            var service = new FileSystemChapterService();

            var result = await service.SplitMergedChapterAsync(CreateWorkspace(root), sourcePath);

            result.CreatedChapters.Select(chapter => chapter.ChapterNumber).Should().Equal(1, 2);
            File.Exists(result.OriginalFilePath).Should().BeTrue();
            File.Exists(Path.Combine(root, "source", "chapters", "0001.txt")).Should().BeTrue();
            File.Exists(Path.Combine(root, "source", "chapters", "0002.txt")).Should().BeTrue();
            (await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0002.txt"))).Should().Contain("Chapter 2");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SplitMergedChapterByPatternAsync_Should_CreateSeparateChapterFilesFromCustomHeadingPattern()
    {
        var root = CreateProjectRoot();
        var sourcePath = Path.Combine(root, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(sourcePath, "第1集 风起\nA\n第2集 云涌\nB");

        try
        {
            var service = new FileSystemChapterService();

            var result = await service.SplitMergedChapterByPatternAsync(CreateWorkspace(root), sourcePath, "^第\\s*\\d+\\s*集");

            result.CreatedChapters.Select(chapter => chapter.ChapterNumber).Should().Equal(1, 2);
            File.Exists(result.OriginalFilePath).Should().BeTrue();
            (await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0002.txt"))).Should().Contain("第2集");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RenameChapterAsync_Should_UpdateFirstMeaningfulLine()
    {
        var root = CreateProjectRoot();
        var sourcePath = Path.Combine(root, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(sourcePath, "\nOld Title\nBody");

        try
        {
            var service = new FileSystemChapterService();

            await service.RenameChapterAsync(CreateWorkspace(root), sourcePath, "New Title");

            var text = await File.ReadAllTextAsync(sourcePath);
            text.Should().Contain("New Title");
            text.Should().NotContain("Old Title");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ReorderChapterAsync_Should_RenameChapterFileToRequestedNumber()
    {
        var root = CreateProjectRoot();
        var sourcePath = Path.Combine(root, "source", "chapters", "0003.txt");
        await File.WriteAllTextAsync(sourcePath, "Chapter 3");

        try
        {
            var service = new FileSystemChapterService();

            await service.ReorderChapterAsync(CreateWorkspace(root), sourcePath, 2);

            File.Exists(Path.Combine(root, "source", "chapters", "0002.txt")).Should().BeTrue();
            File.Exists(sourcePath).Should().BeFalse();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteChapterAsync_Should_RemoveChapterBackupOriginalAndDeleteSegmentPlan()
    {
        var root = CreateProjectRoot();
        var sourcePath = Path.Combine(root, "source", "chapters", "0001.txt");
        var segmentPlanPath = Path.Combine(root, "work", "segments", "chapter-0001.json");
        Directory.CreateDirectory(Path.GetDirectoryName(segmentPlanPath)!);
        await File.WriteAllTextAsync(sourcePath, "Chapter 1");
        await File.WriteAllTextAsync(segmentPlanPath, "{}");

        try
        {
            var service = new FileSystemChapterService();

            var result = await service.DeleteChapterAsync(CreateWorkspace(root), sourcePath);
            var catalog = await service.LoadCatalogAsync(CreateWorkspace(root));

            File.Exists(sourcePath).Should().BeFalse();
            File.Exists(result.BackupFilePath).Should().BeTrue();
            result.DeletedSegmentPlanPath.Should().Be(segmentPlanPath);
            File.Exists(segmentPlanPath).Should().BeFalse();
            catalog.Chapters.Should().BeEmpty();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteChapterAsync_Should_RejectFilesOutsideChapterRootWithMatchingPrefix()
    {
        var root = CreateProjectRoot();
        var outsideRoot = Path.Combine(root, "source", "chapters-old");
        Directory.CreateDirectory(outsideRoot);
        var outsidePath = Path.Combine(outsideRoot, "0001.txt");
        await File.WriteAllTextAsync(outsidePath, "Outside chapter root");

        try
        {
            var service = new FileSystemChapterService();

            var act = () => service.DeleteChapterAsync(CreateWorkspace(root), outsidePath);

            await act.Should().ThrowAsync<FileNotFoundException>();
            File.Exists(outsidePath).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task AutoProcessChaptersAsync_Should_SplitMergedFilesAndNormalizeNumbering()
    {
        var root = CreateProjectRoot();
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"), "Chapter 1\nA\nChapter 2\nB");
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0004.txt"), "Chapter 4\nD");
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "extra.txt"), "Extra\nE");

        try
        {
            var service = new FileSystemChapterService();

            var result = await service.AutoProcessChaptersAsync(CreateWorkspace(root));
            var catalog = await service.LoadCatalogAsync(CreateWorkspace(root));

            result.OriginalFileCount.Should().Be(3);
            result.MergedFilesSplit.Should().Be(1);
            result.CreatedChapterFiles.Should().Be(2);
            result.FinalChapterCount.Should().Be(4);
            result.BackupPaths.Should().ContainSingle(path => File.Exists(path));
            File.Exists(Path.Combine(root, "source", "chapters", "0001.txt")).Should().BeTrue();
            File.Exists(Path.Combine(root, "source", "chapters", "0002.txt")).Should().BeTrue();
            File.Exists(Path.Combine(root, "source", "chapters", "0003.txt")).Should().BeTrue();
            File.Exists(Path.Combine(root, "source", "chapters", "0004.txt")).Should().BeTrue();
            File.Exists(Path.Combine(root, "source", "chapters", "extra.txt")).Should().BeFalse();
            catalog.Warnings.Should().NotContain(warning => warning.Type == ChapterWarningType.MergedChapterCandidate);
            catalog.Warnings.Should().NotContain(warning => warning.Type == ChapterWarningType.MissingChapterNumber);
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
