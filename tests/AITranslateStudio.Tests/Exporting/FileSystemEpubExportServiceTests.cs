using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Reviews;
using AITranslateStudio.Core.Exporting;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Core.Reviews;
using AITranslateStudio.Infrastructure.Exporting;
using FluentAssertions;
using System.IO.Compression;

namespace AITranslateStudio.Tests.Exporting;

public sealed class FileSystemEpubExportServiceTests
{
    [Fact]
    public async Task ExportAsync_Should_CreateEditableEpubWithMetadataTocAndChapters()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var first = await CreateChapterAsync(root, 2, "Chapter Two", "Second paragraph.", ReviewChapterStatus.Approved);
            var second = await CreateChapterAsync(root, 1, "Chapter One", "First paragraph.\n\nSecond line.", ReviewChapterStatus.Approved);
            var service = new FileSystemEpubExportService(new FakeReviewService([first, second]));

            var result = await service.ExportAsync(workspace, new EpubExportOptions());

            result.ChapterCount.Should().Be(2);
            result.ExportedFiles.Should().ContainSingle();

            using var archive = ZipFile.OpenRead(result.ExportedFiles[0]);
            archive.Entries[0].FullName.Should().Be("mimetype");
            ReadEntry(archive, "mimetype").Should().Be("application/epub+zip");
            ReadEntry(archive, "META-INF/container.xml").Should().Contain("OEBPS/package.opf");
            var package = ReadEntry(archive, "OEBPS/package.opf");
            package.Should().Contain("version=\"3.0\"");
            package.Should().Contain("<dc:title>Export Book</dc:title>");
            package.Should().Contain("properties=\"nav\"");
            package.Should().Contain("property=\"dcterms:modified\"");
            ReadEntry(archive, "OEBPS/nav.xhtml").Should().Contain("chapter-0001.xhtml");
            var css = ReadEntry(archive, "OEBPS/styles/book.css");
            css.Should().Contain("padding: 5% 5% 5% 5%;");
            css.Should().Contain("line-height: 1.65;");
            css.Should().Contain("text-indent: 1.5em;");
            css.Should().Contain("p + p");
            var chapterXhtml = ReadEntry(archive, "OEBPS/Text/chapter-0001.xhtml");
            chapterXhtml.Should().Contain("xmlns:epub=\"http://www.idpf.org/2007/ops\"");
            chapterXhtml.Should().Contain("lang=\"vi-VN\"");
            chapterXhtml.Should().Contain("<section epub:type=\"chapter\" class=\"chapter\">");
            chapterXhtml.Should().Contain("<h1>Chapter One</h1>");
            chapterXhtml.Should().Contain("<p>First paragraph.</p>");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExportAsync_Should_IncludeValidCoverAndSkipInvalidCover()
    {
        var root = CreateProjectRoot();

        try
        {
            var coverPath = Path.Combine(root, "assets", "cover.jpg");
            Directory.CreateDirectory(Path.GetDirectoryName(coverPath)!);
            await File.WriteAllBytesAsync(coverPath, [0xFF, 0xD8, 0xFF, 0xE0, 0x00]);
            var workspace = CreateWorkspace(root);
            var chapter = await CreateChapterAsync(root, 1, "Chapter One", "Text.", ReviewChapterStatus.Approved);
            var service = new FileSystemEpubExportService(new FakeReviewService([chapter]));

            var result = await service.ExportAsync(workspace, new EpubExportOptions());

            using var archive = ZipFile.OpenRead(result.ExportedFiles[0]);
            archive.GetEntry("OEBPS/Images/cover.jpg").Should().NotBeNull();
            archive.GetEntry("OEBPS/Text/cover.xhtml").Should().NotBeNull();
            var package = ReadEntry(archive, "OEBPS/package.opf");
            package.Should().Contain("cover-image");
            package.Should().Contain("cover-page");
            ReadEntry(archive, "OEBPS/Text/cover.xhtml").Should().Contain("epub:type=\"cover\"");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExportAsync_Should_UseFirstLineAsChapterTitleWhenRequested()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapter = await CreateChapterAsync(root, 1, "0001", "Chuong 1: Bat dau\n\nNoi dung chuong.", ReviewChapterStatus.Approved);
            var service = new FileSystemEpubExportService(new FakeReviewService([chapter]));

            var result = await service.ExportAsync(workspace, new EpubExportOptions
            {
                ChapterTitleMode = EpubChapterTitleMode.FirstLine,
                RemoveFirstLineWhenUsedAsTitle = true
            });

            using var archive = ZipFile.OpenRead(result.ExportedFiles[0]);
            ReadEntry(archive, "OEBPS/nav.xhtml").Should().Contain("Chuong 1: Bat dau");
            var chapterXhtml = ReadEntry(archive, "OEBPS/Text/chapter-0001.xhtml");
            chapterXhtml.Should().Contain("<h1>Chuong 1: Bat dau</h1>");
            chapterXhtml.Should().Contain("<p>Noi dung chuong.</p>");
            chapterXhtml.Should().NotContain("<p>Chuong 1: Bat dau</p>");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExportAsync_Should_ApplyChapterTitlePatternAndMetadataOverrides()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapter = await CreateChapterAsync(root, 7, "Fallback", "Ten that\n\nText.", ReviewChapterStatus.Approved);
            var service = new FileSystemEpubExportService(new FakeReviewService([chapter]));

            var result = await service.ExportAsync(workspace, new EpubExportOptions
            {
                BookTitle = "Ten truyen",
                Author = "Tac gia",
                Language = "vi",
                ChapterTitleMode = EpubChapterTitleMode.Pattern,
                ChapterTitlePattern = "Chuong {number}: {title}"
            });

            using var archive = ZipFile.OpenRead(result.ExportedFiles[0]);
            var package = ReadEntry(archive, "OEBPS/package.opf");
            package.Should().Contain("<dc:title>Ten truyen</dc:title>");
            package.Should().Contain("""<dc:creator id="creator">Tac gia</dc:creator>""");
            package.Should().Contain("""property="role" scheme="marc:relators">aut</meta>""");
            package.Should().Contain("<dc:language>vi</dc:language>");
            ReadEntry(archive, "OEBPS/nav.xhtml").Should().Contain("Chuong 7: Ten that");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExportAsync_Should_ApplyCustomLayoutOptionsToCss()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapter = await CreateChapterAsync(root, 1, "Chapter One", "Text.", ReviewChapterStatus.Approved);
            var service = new FileSystemEpubExportService(new FakeReviewService([chapter]));

            var result = await service.ExportAsync(workspace, new EpubExportOptions
            {
                BodyMarginTopPercent = 4,
                BodyMarginRightPercent = 6,
                BodyMarginBottomPercent = 7,
                BodyMarginLeftPercent = 8,
                LineHeight = 1.8,
                ParagraphIndentEm = 2,
                ParagraphSpacingEm = 0.5,
                ChapterTitleFontSizeEm = 1.6,
                ChapterTitleBottomMarginEm = 2.2
            });

            using var archive = ZipFile.OpenRead(result.ExportedFiles[0]);
            var css = ReadEntry(archive, "OEBPS/styles/book.css");
            css.Should().Contain("padding: 4% 6% 7% 8%;");
            css.Should().Contain("line-height: 1.8;");
            css.Should().Contain("text-indent: 2em;");
            css.Should().Contain("margin-top: 0.5em;");
            css.Should().Contain("font-size: 1.6em;");
            css.Should().Contain("margin: 0 0 2.2em 0;");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExportAsync_Should_RequireApprovedChapters()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var chapter = await CreateChapterAsync(root, 1, "Chapter One", "Draft.", ReviewChapterStatus.Reviewing);
            var service = new FileSystemEpubExportService(new FakeReviewService([chapter]));

            var export = async () => await service.ExportAsync(workspace, new EpubExportOptions());

            await export.Should().ThrowAsync<InvalidOperationException>();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ExportAsync_Should_ExportAllTranslatedChaptersWhenRequested()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var approved = await CreateChapterAsync(root, 1, "Approved", "Approved text.", ReviewChapterStatus.Approved);
            var reviewing = await CreateChapterAsync(root, 2, "Reviewing", "Draft text.", ReviewChapterStatus.Reviewing);
            var service = new FileSystemEpubExportService(new FakeReviewService([approved, reviewing]));

            var result = await service.ExportAsync(workspace, new EpubExportOptions
            {
                Scope = TextExportScope.AllTranslated
            });

            result.ChapterCount.Should().Be(2);
            using var archive = ZipFile.OpenRead(result.ExportedFiles[0]);
            ReadEntry(archive, "OEBPS/Text/chapter-0001.xhtml").Should().Contain("Approved text.");
            ReadEntry(archive, "OEBPS/Text/chapter-0002.xhtml").Should().Contain("Draft text.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string ReadEntry(ZipArchive archive, string path)
    {
        var entry = archive.GetEntry(path);
        entry.Should().NotBeNull(path);
        using var stream = entry!.Open();
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static async Task<ReviewChapter> CreateChapterAsync(string root, int number, string title, string text, ReviewChapterStatus status)
    {
        var draftPath = Path.Combine(root, "translations", "polished", $"chapter-{number:0000}.txt");
        var finalPath = Path.Combine(root, "translations", "final", $"chapter-{number:0000}.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(draftPath)!);
        Directory.CreateDirectory(Path.GetDirectoryName(finalPath)!);
        await File.WriteAllTextAsync(draftPath, text);

        if (status is ReviewChapterStatus.Approved or ReviewChapterStatus.Exported)
        {
            await File.WriteAllTextAsync(finalPath, text);
        }

        return new ReviewChapter
        {
            ChapterNumber = number,
            Title = title,
            DraftPath = draftPath,
            FinalPath = status is ReviewChapterStatus.Approved or ReviewChapterStatus.Exported ? finalPath : null,
            Status = status
        };
    }

    private static ProjectWorkspace CreateWorkspace(string root)
    {
        return new ProjectWorkspace(root, new ProjectMetadata
        {
            Title = "Export Book",
            Author = "Author Name",
            Translator = "Translator Name",
            TargetLanguage = "vi-VN",
            Description = "Description text.",
            CoverImage = "assets/cover.jpg"
        });
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Epub.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "exports", "epub"));
        Directory.CreateDirectory(Path.Combine(root, "logs"));
        return root;
    }

    private sealed class FakeReviewService : IReviewService
    {
        private readonly IReadOnlyList<ReviewChapter> _chapters;

        public FakeReviewService(IReadOnlyList<ReviewChapter> chapters)
        {
            _chapters = chapters;
        }

        public Task<IReadOnlyList<ReviewChapter>> LoadReviewQueueAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_chapters);
        }

        public Task<ReviewChapter?> LoadReviewChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<string> LoadDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewChapter> SaveDraftTextAsync(ProjectWorkspace workspace, int chapterNumber, string text, ReviewVersionType versionType = ReviewVersionType.ManualEdit, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewChapter> MarkReviewingAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewChapter> RejectChapterAsync(ProjectWorkspace workspace, int chapterNumber, string reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewChapter> ReopenChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewChapter> ApproveChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ReviewVersion>> LoadVersionsAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewVersion> CreateVersionAsync(ProjectWorkspace workspace, int chapterNumber, ReviewVersionType versionType, string notes = "", string author = "AI Translate Studio", CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewChapter> RestoreVersionAsync(ProjectWorkspace workspace, int chapterNumber, Guid versionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeleteReviewChapterAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task ClearReviewQueueAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewPatch> CreatePatchAsync(ProjectWorkspace workspace, ReviewPatch patch, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewPatch> UpdatePatchAsync(ProjectWorkspace workspace, ReviewPatch patch, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<ReviewPatch>> LoadPatchesAsync(ProjectWorkspace workspace, int chapterNumber, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewPatchPreview> PreviewPatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewPatch> AcceptPatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ReviewPatch> RejectPatchAsync(ProjectWorkspace workspace, Guid patchId, string reason, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeletePatchAsync(ProjectWorkspace workspace, Guid patchId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
