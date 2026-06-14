using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Segments;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Infrastructure.Segments;
using FluentAssertions;

namespace AITranslateStudio.Tests.Segments;

public sealed class FileSystemSegmentServiceTests
{
    [Fact]
    public async Task CreatePlanAsync_Should_CreateDeterministicParagraphSegmentsAndPersistPlan()
    {
        var root = CreateProjectRoot();
        var chapterPath = Path.Combine(root, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(chapterPath, "Paragraph one has enough text.\n\nParagraph two has enough text.\n\nParagraph three has enough text.");

        try
        {
            var service = new FileSystemSegmentService();
            var workspace = CreateWorkspace(root);
            var settings = new SegmentSettings { TargetTokens = 8, MaximumTokens = 20 };

            var firstPlan = await service.CreatePlanAsync(workspace, chapterPath, settings);
            var secondPlan = await service.CreatePlanAsync(workspace, chapterPath, settings);
            var loadedPlan = await service.LoadPlanAsync(workspace, chapterPath);

            firstPlan.Segments.Should().HaveCountGreaterThan(1);
            firstPlan.Segments.Select(segment => segment.SourceTextHash).Should().Equal(secondPlan.Segments.Select(segment => segment.SourceTextHash));
            loadedPlan.Should().NotBeNull();
            File.Exists(Path.Combine(root, "work", "segments", "chapter-0001.json")).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CreatePlanAsync_Should_SplitLargeParagraphBySentence()
    {
        var root = CreateProjectRoot();
        var chapterPath = Path.Combine(root, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(chapterPath, "Sentence one has several words. Sentence two has several words. Sentence three has several words.");

        try
        {
            var service = new FileSystemSegmentService();

            var plan = await service.CreatePlanAsync(CreateWorkspace(root), chapterPath, new SegmentSettings { TargetTokens = 6, MaximumTokens = 18 });

            plan.Segments.Should().HaveCountGreaterThan(1);
            plan.Segments.Should().OnlyContain(segment => segment.TokenCount <= 18);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CreatePlanAsync_Should_UseForcedSplitWhenSingleSentenceIsTooLarge()
    {
        var root = CreateProjectRoot();
        var chapterPath = Path.Combine(root, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(chapterPath, new string('a', 100));

        try
        {
            var service = new FileSystemSegmentService();

            var plan = await service.CreatePlanAsync(CreateWorkspace(root), chapterPath, new SegmentSettings { TargetTokens = 5, MaximumTokens = 5 });

            plan.Segments.Should().HaveCountGreaterThan(1);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CreatePlanAsync_Should_AddOverlapContextWhenEnabled()
    {
        var root = CreateProjectRoot();
        var chapterPath = Path.Combine(root, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(chapterPath, "First paragraph has enough text.\n\nSecond paragraph has enough text.");

        try
        {
            var service = new FileSystemSegmentService();

            var plan = await service.CreatePlanAsync(
                CreateWorkspace(root),
                chapterPath,
                new SegmentSettings { TargetTokens = 6, MaximumTokens = 20, IncludeOverlapContext = true, OverlapTokenLimit = 4 });

            plan.Segments.Should().HaveCountGreaterThan(1);
            plan.Segments[1].PreviousContext.Should().NotBeNullOrWhiteSpace();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task LoadPlanAsync_Should_ReturnNullWhenChapterSourceChanged()
    {
        var root = CreateProjectRoot();
        var chapterPath = Path.Combine(root, "source", "chapters", "0001.txt");
        await File.WriteAllTextAsync(chapterPath, "Original paragraph.");

        try
        {
            var service = new FileSystemSegmentService();
            var workspace = CreateWorkspace(root);
            await service.CreatePlanAsync(workspace, chapterPath, new SegmentSettings { TargetTokens = 5, MaximumTokens = 20 });
            await File.WriteAllTextAsync(chapterPath, "Updated paragraph.");

            var loadedPlan = await service.LoadPlanAsync(workspace, chapterPath);

            loadedPlan.Should().BeNull();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CreatePlanAsync_Should_RejectFilesOutsideChapterRootWithMatchingPrefix()
    {
        var root = CreateProjectRoot();
        var outsideRoot = Path.Combine(root, "source", "chapters-old");
        Directory.CreateDirectory(outsideRoot);
        var outsidePath = Path.Combine(outsideRoot, "0001.txt");
        await File.WriteAllTextAsync(outsidePath, "Outside chapter root");

        try
        {
            var service = new FileSystemSegmentService();

            var act = () => service.CreatePlanAsync(CreateWorkspace(root), outsidePath, new SegmentSettings());

            await act.Should().ThrowAsync<FileNotFoundException>();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task MergeTranslatedSegmentsAsync_Should_MergeSegmentsInOrder()
    {
        var service = new FileSystemSegmentService();

        var merged = await service.MergeTranslatedSegmentsAsync(["One", "Two"]);

        merged.Should().Be($"One{Environment.NewLine}{Environment.NewLine}Two");
    }

    private static ProjectWorkspace CreateWorkspace(string root)
    {
        return new ProjectWorkspace(root, new ProjectMetadata { Title = "Segment Test" });
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Segments.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "source", "chapters"));
        Directory.CreateDirectory(Path.Combine(root, "work", "segments"));
        return root;
    }
}
