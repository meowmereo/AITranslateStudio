using AITranslateStudio.Application.Importing;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Infrastructure.Importing;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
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
    public async Task ImportAsync_Should_ImportMarkdownAndSkipUnsupportedFiles()
    {
        var root = CreateProjectRoot();
        var markdownFile = Path.Combine(Path.GetTempPath(), $"source-{Guid.NewGuid():N}.markdown");
        var unsupportedFile = Path.Combine(Path.GetTempPath(), $"cover-{Guid.NewGuid():N}.png");
        await File.WriteAllTextAsync(markdownFile, "# Chapter\n\nContent");
        await File.WriteAllBytesAsync(unsupportedFile, [1, 2, 3]);

        try
        {
            var service = new FileSystemSourceImportService();
            var workspace = CreateWorkspace(root);

            var result = await service.ImportAsync(new ImportSourceRequest(workspace, [markdownFile, unsupportedFile]));

            result.ImportedCount.Should().Be(1);
            result.SkippedCount.Should().Be(1);
            (await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"))).Should().Contain("# Chapter");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            File.Delete(markdownFile);
            File.Delete(unsupportedFile);
        }
    }

    [Fact]
    public async Task ImportAsync_Should_ImportFolderRecursively()
    {
        var root = CreateProjectRoot();
        var sourceFolder = Path.Combine(Path.GetTempPath(), $"source-folder-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(sourceFolder, "nested"));
        await File.WriteAllTextAsync(Path.Combine(sourceFolder, "001.txt"), "First");
        await File.WriteAllTextAsync(Path.Combine(sourceFolder, "nested", "002.md"), "Second");

        try
        {
            var service = new FileSystemSourceImportService();
            var workspace = CreateWorkspace(root);

            var result = await service.ImportAsync(new ImportSourceRequest(workspace, [sourceFolder]));

            result.ImportedCount.Should().Be(2);
            File.Exists(Path.Combine(root, "source", "chapters", "0001.txt")).Should().BeTrue();
            File.Exists(Path.Combine(root, "source", "chapters", "0002.txt")).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            Directory.Delete(sourceFolder, recursive: true);
        }
    }

    [Fact]
    public async Task ImportAsync_Should_SkipProjectOwnedFoldersWhenImportingProjectRoot()
    {
        var root = CreateProjectRoot();
        var rawFolder = Path.Combine(root, "raw");
        Directory.CreateDirectory(rawFolder);
        Directory.CreateDirectory(Path.Combine(root, "work", "cache"));
        Directory.CreateDirectory(Path.Combine(root, "exports", "txt"));
        await File.WriteAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"), "Generated chapter");
        await File.WriteAllTextAsync(Path.Combine(root, "source", "original_import", "old.txt"), "Original copy");
        await File.WriteAllTextAsync(Path.Combine(root, "work", "cache", "temporary.txt"), "Cache file");
        await File.WriteAllTextAsync(Path.Combine(root, "exports", "txt", "translated.txt"), "Exported file");
        await File.WriteAllTextAsync(Path.Combine(rawFolder, "chapter-raw.txt"), "Raw chapter");

        try
        {
            var service = new FileSystemSourceImportService();
            var workspace = CreateWorkspace(root);

            var result = await service.ImportAsync(new ImportSourceRequest(workspace, [root]));

            result.ImportedCount.Should().Be(1);
            File.Exists(Path.Combine(root, "source", "chapters", "0002.txt")).Should().BeTrue();
            (await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0002.txt"))).Should().Be("Raw chapter");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ImportAsync_Should_ImportDocx()
    {
        var root = CreateProjectRoot();
        var docxPath = Path.Combine(Path.GetTempPath(), $"source-{Guid.NewGuid():N}.docx");
        CreateDocx(docxPath, "Paragraph one", "Paragraph two");

        try
        {
            var service = new FileSystemSourceImportService();
            var workspace = CreateWorkspace(root);

            var result = await service.ImportAsync(new ImportSourceRequest(workspace, [docxPath]));

            result.ImportedCount.Should().Be(1);
            var chapterText = await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"));
            chapterText.Should().Contain("Paragraph one");
            chapterText.Should().Contain("Paragraph two");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            File.Delete(docxPath);
        }
    }

    [Fact]
    public async Task ImportAsync_Should_ImportEpubHtmlContent()
    {
        var root = CreateProjectRoot();
        var epubPath = Path.Combine(Path.GetTempPath(), $"source-{Guid.NewGuid():N}.epub");
        CreateEpub(epubPath);

        try
        {
            var service = new FileSystemSourceImportService();
            var workspace = CreateWorkspace(root);

            var result = await service.ImportAsync(new ImportSourceRequest(workspace, [epubPath]));

            result.ImportedCount.Should().Be(1);
            var chapterText = await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"));
            chapterText.Should().Contain("EPUB Title");
            chapterText.Should().Contain("Body & text");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            File.Delete(epubPath);
        }
    }

    [Fact]
    public async Task ImportAsync_Should_ImportEpubSpineItemsAsSeparateChapters()
    {
        var root = CreateProjectRoot();
        var epubPath = Path.Combine(Path.GetTempPath(), $"source-{Guid.NewGuid():N}.epub");
        CreateSpineEpub(epubPath);

        try
        {
            var service = new FileSystemSourceImportService();
            var workspace = CreateWorkspace(root);

            var result = await service.ImportAsync(new ImportSourceRequest(workspace, [epubPath]));

            result.ImportedCount.Should().Be(2);
            (await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"))).Should().Contain("第一章");
            (await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"))).Should().Contain("正文一");
            (await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0002.txt"))).Should().Contain("第二章");
            (await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0002.txt"))).Should().Contain("正文二");
            (await File.ReadAllTextAsync(Path.Combine(root, "source", "chapters", "0001.txt"))).Should().NotContain("Contents");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            File.Delete(epubPath);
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

    private static void CreateDocx(string path, params string[] paragraphs)
    {
        using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var mainPart = document.AddMainDocumentPart();
        mainPart.Document = new Document(new Body(paragraphs.Select(text => new Paragraph(new Run(new Text(text))))));
    }

    private static void CreateEpub(string path)
    {
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        var entry = archive.CreateEntry("OEBPS/chapter01.xhtml");

        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write("<html><body><h1>EPUB Title</h1><p>Body &amp; text</p></body></html>");
    }

    private static void CreateSpineEpub(string path)
    {
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        WriteZipEntry(archive, "META-INF/container.xml",
            """
            <?xml version="1.0" encoding="UTF-8"?>
            <container version="1.0" xmlns="urn:oasis:names:tc:opendocument:xmlns:container">
              <rootfiles>
                <rootfile full-path="OEBPS/package.opf" media-type="application/oebps-package+xml"/>
              </rootfiles>
            </container>
            """);
        WriteZipEntry(archive, "OEBPS/package.opf",
            """
            <?xml version="1.0" encoding="UTF-8"?>
            <package xmlns="http://www.idpf.org/2007/opf" version="3.0">
              <manifest>
                <item id="nav" href="nav.xhtml" media-type="application/xhtml+xml" properties="nav"/>
                <item id="cover" href="cover.xhtml" media-type="application/xhtml+xml"/>
                <item id="c1" href="Text/chapter01.xhtml" media-type="application/xhtml+xml"/>
                <item id="c2" href="Text/chapter02.xhtml" media-type="application/xhtml+xml"/>
              </manifest>
              <spine>
                <itemref idref="cover" linear="no"/>
                <itemref idref="c1"/>
                <itemref idref="c2"/>
              </spine>
            </package>
            """);
        WriteZipEntry(archive, "OEBPS/nav.xhtml", "<html><body><nav><h1>Contents</h1></nav></body></html>");
        WriteZipEntry(archive, "OEBPS/cover.xhtml", "<html><body><img src=\"cover.jpg\" /></body></html>");
        WriteZipEntry(archive, "OEBPS/Text/chapter01.xhtml", "<html><body><h1>第一章</h1><p>正文一</p></body></html>");
        WriteZipEntry(archive, "OEBPS/Text/chapter02.xhtml", "<html><body><h1>第二章</h1><p>正文二</p></body></html>");
    }

    private static void WriteZipEntry(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Import.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "source", "chapters"));
        Directory.CreateDirectory(Path.Combine(root, "source", "original_import"));
        return root;
    }
}
