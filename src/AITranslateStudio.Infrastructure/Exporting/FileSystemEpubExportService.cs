using AITranslateStudio.Application.Exporting;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Reviews;
using AITranslateStudio.Core.Exporting;
using AITranslateStudio.Core.Reviews;
using System.IO.Compression;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.Exporting;

public sealed partial class FileSystemEpubExportService : IEpubExportService
{
    private readonly IReviewService _reviewService;

    public FileSystemEpubExportService(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    public async Task<TextExportResult> ExportAsync(ProjectWorkspace workspace, EpubExportOptions options, CancellationToken cancellationToken = default)
    {
        var chapters = (await _reviewService.LoadReviewQueueAsync(workspace, cancellationToken).ConfigureAwait(false))
            .Where(chapter => ShouldExport(chapter, options.Scope))
            .OrderBy(chapter => chapter.ChapterNumber)
            .ToArray();

        if (chapters.Length == 0)
        {
            throw new InvalidOperationException(options.Scope == TextExportScope.ApprovedOnly
                ? "No approved chapters are available for EPUB export."
                : "No translated chapters are available for EPUB export.");
        }

        var metadata = CreateMetadata(workspace, options);
        var targetPath = string.IsNullOrWhiteSpace(options.TargetFilePath)
            ? Path.Combine(workspace.RootPath, "exports", "epub", $"{SanitizeFileName(metadata.Title)}.epub")
            : Path.GetFullPath(options.TargetFilePath);
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

        if (File.Exists(targetPath))
        {
            File.Delete(targetPath);
        }

        var warnings = new List<string>();
        var cover = options.IncludeCoverIfValid ? ResolveValidCover(workspace, options, warnings) : null;

        using (var archive = ZipFile.Open(targetPath, ZipArchiveMode.Create))
        {
            var mimeEntry = archive.CreateEntry("mimetype", CompressionLevel.NoCompression);
            await using (var stream = mimeEntry.Open())
            await using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                await writer.WriteAsync("application/epub+zip").ConfigureAwait(false);
            }

            await WriteEntryAsync(archive, "META-INF/container.xml", CreateContainerXml(), cancellationToken).ConfigureAwait(false);
            await WriteEntryAsync(archive, "OEBPS/styles/book.css", CreateCss(options), cancellationToken).ConfigureAwait(false);

            var chapterItems = new List<EpubChapterItem>();
            foreach (var chapter in chapters)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var text = await ReadExportTextAsync(chapter, options.Scope, cancellationToken).ConfigureAwait(false);
                var item = CreateChapterItem(chapter, text, options);
                var fileName = $"chapter-{chapter.ChapterNumber:0000}.xhtml";
                item = item with { FileName = fileName };
                await WriteEntryAsync(archive, $"OEBPS/Text/{fileName}", CreateChapterXhtml(metadata, item), cancellationToken).ConfigureAwait(false);
                chapterItems.Add(item);
            }

            if (cover is not null)
            {
                archive.CreateEntryFromFile(cover.Path, $"OEBPS/Images/{cover.FileName}", CompressionLevel.Optimal);
                await WriteEntryAsync(archive, "OEBPS/Text/cover.xhtml", CreateCoverXhtml(metadata, cover), cancellationToken).ConfigureAwait(false);
            }

            if (options.IncludeEpub3Navigation)
            {
                await WriteEntryAsync(archive, "OEBPS/nav.xhtml", CreateNavXhtml(metadata, chapterItems), cancellationToken).ConfigureAwait(false);
            }

            await WriteEntryAsync(archive, "OEBPS/package.opf", CreatePackageOpf(metadata, chapterItems, cover, options), cancellationToken).ConfigureAwait(false);
        }

        await AppendExportLogAsync(workspace, $"EPUB export completed. Chapters={chapters.Length} File={targetPath}", cancellationToken).ConfigureAwait(false);

        return new TextExportResult
        {
            ChapterCount = chapters.Length,
            ExportedFiles = [targetPath],
            Warnings = warnings
        };
    }

    private static bool ShouldExport(ReviewChapter chapter, TextExportScope scope)
    {
        return scope == TextExportScope.AllTranslated
            ? chapter.Status is ReviewChapterStatus.Translated or ReviewChapterStatus.Reviewing or ReviewChapterStatus.Approved or ReviewChapterStatus.Exported
            : chapter.Status is ReviewChapterStatus.Approved or ReviewChapterStatus.Exported;
    }

    private static async Task<string> ReadExportTextAsync(ReviewChapter chapter, TextExportScope scope, CancellationToken cancellationToken)
    {
        var path = scope == TextExportScope.ApprovedOnly
            ? chapter.FinalPath
            : chapter.FinalPath ?? chapter.DraftPath;

        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            throw new FileNotFoundException("EPUB export source text was not found.", path ?? chapter.DraftPath);
        }

        return await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
    }

    private static EpubMetadata CreateMetadata(ProjectWorkspace workspace, EpubExportOptions options)
    {
        return new EpubMetadata(
            workspace.Metadata.Id.ToString(),
            FirstNonBlank(options.BookTitle, workspace.Metadata.Title, "book"),
            FirstNonBlank(options.Author, workspace.Metadata.Author, "Unknown"),
            FirstNonBlank(options.Translator, workspace.Metadata.Translator, "AI Translate Studio"),
            FirstNonBlank(options.Language, workspace.Metadata.TargetLanguage, "vi-VN"),
            FirstNonBlank(options.Description, workspace.Metadata.Description, string.Empty));
    }

    private static string CreateContainerXml()
    {
        return """
            <?xml version="1.0" encoding="UTF-8"?>
            <container version="1.0" xmlns="urn:oasis:names:tc:opendocument:xmlns:container">
              <rootfiles>
                <rootfile full-path="OEBPS/package.opf" media-type="application/oebps-package+xml"/>
              </rootfiles>
            </container>
            """;
    }

    private static string CreatePackageOpf(EpubMetadata metadata, IReadOnlyList<EpubChapterItem> chapters, EpubCover? cover, EpubExportOptions options)
    {
        var manifest = new StringBuilder();
        if (options.IncludeEpub3Navigation)
        {
            manifest.AppendLine("""    <item id="nav" href="nav.xhtml" media-type="application/xhtml+xml" properties="nav"/>""");
        }

        manifest.AppendLine("""    <item id="css" href="styles/book.css" media-type="text/css"/>""");
        foreach (var chapter in chapters)
        {
            manifest.AppendLine($"""    <item id="chapter-{chapter.Number:0000}" href="Text/{chapter.FileName}" media-type="application/xhtml+xml"/>""");
        }

        if (cover is not null)
        {
            manifest.AppendLine($"""    <item id="cover-image" href="Images/{cover.FileName}" media-type="{cover.MediaType}" properties="cover-image"/>""");
            manifest.AppendLine("""    <item id="cover-page" href="Text/cover.xhtml" media-type="application/xhtml+xml"/>""");
        }

        var spineItems = new List<string>();
        if (cover is not null)
        {
            spineItems.Add("""    <itemref idref="cover-page" linear="no"/>""");
        }

        spineItems.AddRange(chapters.Select(chapter => $"""    <itemref idref="chapter-{chapter.Number:0000}"/>"""));
        var spine = string.Join(Environment.NewLine, spineItems);
        var modified = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        var coverMeta = cover is null ? string.Empty : """    <meta name="cover" content="cover-image"/>""";

        return $$"""
            <?xml version="1.0" encoding="UTF-8"?>
            <package xmlns="http://www.idpf.org/2007/opf" version="3.0" unique-identifier="book-id" xml:lang="{{SecurityElement.Escape(metadata.Language)}}">
              <metadata xmlns:dc="http://purl.org/dc/elements/1.1/">
                <dc:identifier id="book-id">{{SecurityElement.Escape(metadata.Id)}}</dc:identifier>
                <dc:title>{{SecurityElement.Escape(metadata.Title)}}</dc:title>
                <dc:creator id="creator">{{SecurityElement.Escape(metadata.Author)}}</dc:creator>
                <meta refines="#creator" property="role" scheme="marc:relators">aut</meta>
                <meta refines="#creator" property="file-as">{{SecurityElement.Escape(metadata.Author)}}</meta>
                <dc:contributor id="translator">{{SecurityElement.Escape(metadata.Translator)}}</dc:contributor>
                <meta refines="#translator" property="role" scheme="marc:relators">trl</meta>
                <dc:language>{{SecurityElement.Escape(metadata.Language)}}</dc:language>
                <dc:description>{{SecurityElement.Escape(metadata.Description)}}</dc:description>
            {{coverMeta}}
                <meta property="dcterms:modified">{{modified}}</meta>
              </metadata>
              <manifest>
            {{manifest.ToString().TrimEnd()}}
              </manifest>
              <spine>
            {{spine}}
              </spine>
            </package>
            """;
    }

    private static string CreateNavXhtml(EpubMetadata metadata, IReadOnlyList<EpubChapterItem> chapters)
    {
        var items = string.Join(Environment.NewLine, chapters.Select(chapter =>
            $"""        <li><a href="Text/{chapter.FileName}">{SecurityElement.Escape(chapter.Title)}</a></li>"""));

        return $$"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE html>
            <html xmlns="http://www.w3.org/1999/xhtml" xmlns:epub="http://www.idpf.org/2007/ops" lang="{{SecurityElement.Escape(metadata.Language)}}" xml:lang="{{SecurityElement.Escape(metadata.Language)}}">
            <head>
              <title>{{SecurityElement.Escape(metadata.Title)}} - Contents</title>
              <link rel="stylesheet" type="text/css" href="styles/book.css"/>
            </head>
            <body>
              <nav epub:type="toc" id="toc">
                <h1>Contents</h1>
                <ol>
            {{items}}
                </ol>
              </nav>
            </body>
            </html>
            """;
    }

    private static string CreateCoverXhtml(EpubMetadata metadata, EpubCover cover)
    {
        return $$"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE html>
            <html xmlns="http://www.w3.org/1999/xhtml" xmlns:epub="http://www.idpf.org/2007/ops" lang="{{SecurityElement.Escape(metadata.Language)}}" xml:lang="{{SecurityElement.Escape(metadata.Language)}}">
            <head>
              <title>{{SecurityElement.Escape(metadata.Title)}} - Cover</title>
              <link rel="stylesheet" type="text/css" href="../styles/book.css"/>
            </head>
            <body class="cover">
              <section epub:type="cover">
                <img alt="Cover" src="../Images/{{SecurityElement.Escape(cover.FileName)}}"/>
              </section>
            </body>
            </html>
            """;
    }

    private static EpubChapterItem CreateChapterItem(ReviewChapter chapter, string text, EpubExportOptions options)
    {
        var firstLine = GetFirstNonEmptyLine(text);
        var reviewTitle = CleanTitle(chapter.Title, chapter.ChapterNumber);
        var title = options.ChapterTitleMode switch
        {
            EpubChapterTitleMode.FirstLine => string.IsNullOrWhiteSpace(firstLine) ? reviewTitle : firstLine,
            EpubChapterTitleMode.Pattern => ApplyChapterTitlePattern(options.ChapterTitlePattern, chapter, firstLine, reviewTitle),
            _ => reviewTitle
        };
        var body = ShouldRemoveFirstLine(options, firstLine) ? RemoveFirstNonEmptyLine(text) : text;

        return new EpubChapterItem(chapter.ChapterNumber, title, string.Empty, body);
    }

    private static string CreateChapterXhtml(EpubMetadata metadata, EpubChapterItem chapter)
    {
        var paragraphs = NormalizeText(chapter.Text)
            .Split([Environment.NewLine + Environment.NewLine], StringSplitOptions.RemoveEmptyEntries)
            .Select(paragraph => $"    <p>{SecurityElement.Escape(paragraph.Trim()).Replace(Environment.NewLine, "<br/>", StringComparison.Ordinal)}</p>");

        return $$"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE html>
            <html xmlns="http://www.w3.org/1999/xhtml" xmlns:epub="http://www.idpf.org/2007/ops" lang="{{SecurityElement.Escape(metadata.Language)}}" xml:lang="{{SecurityElement.Escape(metadata.Language)}}">
            <head>
              <title>{{SecurityElement.Escape(chapter.Title)}}</title>
              <link rel="stylesheet" type="text/css" href="../styles/book.css"/>
            </head>
            <body>
              <section epub:type="chapter" class="chapter">
              <h1>{{SecurityElement.Escape(chapter.Title)}}</h1>
            {{string.Join(Environment.NewLine, paragraphs)}}
              </section>
            </body>
            </html>
            """;
    }

    private static string CreateCss(EpubExportOptions options)
    {
        var marginTop = FormatCssNumber(Clamp(options.BodyMarginTopPercent, 0, 15));
        var marginRight = FormatCssNumber(Clamp(options.BodyMarginRightPercent, 0, 15));
        var marginBottom = FormatCssNumber(Clamp(options.BodyMarginBottomPercent, 0, 15));
        var marginLeft = FormatCssNumber(Clamp(options.BodyMarginLeftPercent, 0, 15));
        var lineHeight = FormatCssNumber(Clamp(options.LineHeight, 1.1, 2.4));
        var paragraphIndent = FormatCssNumber(Clamp(options.ParagraphIndentEm, 0, 4));
        var paragraphSpacing = FormatCssNumber(Clamp(options.ParagraphSpacingEm, 0, 2));
        var titleFontSize = FormatCssNumber(Clamp(options.ChapterTitleFontSizeEm, 1, 3));
        var titleBottomMargin = FormatCssNumber(Clamp(options.ChapterTitleBottomMarginEm, 0.5, 4));

        return $$"""
            html {
              margin: 0;
              padding: 0;
            }

            body {
              font-family: serif;
              line-height: {{lineHeight}};
              margin: 0;
              padding: {{marginTop}}% {{marginRight}}% {{marginBottom}}% {{marginLeft}}%;
              text-align: justify;
              widows: 2;
              orphans: 2;
            }

            .chapter h1 {
              font-size: {{titleFontSize}}em;
              line-height: 1.3;
              text-align: center;
              margin: 0 0 {{titleBottomMargin}}em 0;
              padding: 0;
              font-weight: bold;
              page-break-after: avoid;
              break-after: avoid;
            }

            p {
              margin: 0;
              text-indent: {{paragraphIndent}}em;
            }

            p + p {
              margin-top: {{paragraphSpacing}}em;
            }

            nav {
              padding: {{marginTop}}% {{marginRight}}% {{marginBottom}}% {{marginLeft}}%;
            }

            nav h1 {
              text-align: center;
              margin: 0 0 1.2em 0;
            }

            nav ol {
              list-style-type: decimal;
              margin: 0;
              padding-left: 1.4em;
            }

            nav li {
              margin: 0.4em 0;
            }

            body.cover {
              margin: 0;
              padding: 0;
              text-align: center;
            }

            body.cover section {
              margin: 0;
              padding: 0;
            }

            body.cover img {
              max-width: 100%;
              max-height: 100vh;
              object-fit: contain;
            }
            """;
    }

    private static double Clamp(double value, double minimum, double maximum)
    {
        return double.IsFinite(value) ? Math.Clamp(value, minimum, maximum) : minimum;
    }

    private static string FormatCssNumber(double value)
    {
        return value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static EpubCover? ResolveValidCover(ProjectWorkspace workspace, EpubExportOptions options, List<string> warnings)
    {
        var coverValue = FirstNonBlank(options.CoverImagePath, workspace.Metadata.CoverImage, string.Empty);
        if (string.IsNullOrWhiteSpace(coverValue))
        {
            return null;
        }

        var coverPath = Path.IsPathRooted(coverValue)
            ? Path.GetFullPath(coverValue)
            : Path.GetFullPath(Path.Combine(workspace.RootPath, coverValue));
        if (!File.Exists(coverPath))
        {
            warnings.Add("Cover image was not found and was skipped.");
            return null;
        }

        var extension = Path.GetExtension(coverPath).ToLowerInvariant();
        var mediaType = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => null
        };

        if (mediaType is null || !HasValidImageSignature(coverPath, extension))
        {
            warnings.Add("Cover image is not a valid JPG or PNG and was skipped.");
            return null;
        }

        return new EpubCover(coverPath, "cover" + extension, mediaType);
    }

    private static bool HasValidImageSignature(string path, string extension)
    {
        Span<byte> buffer = stackalloc byte[8];
        using var stream = File.OpenRead(path);
        var read = stream.Read(buffer);

        return extension switch
        {
            ".jpg" or ".jpeg" => read >= 3 && buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF,
            ".png" => read >= 8 && buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47 && buffer[4] == 0x0D && buffer[5] == 0x0A && buffer[6] == 0x1A && buffer[7] == 0x0A,
            _ => false
        };
    }

    private static async Task WriteEntryAsync(ZipArchive archive, string path, string content, CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        await using var stream = entry.Open();
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        await writer.WriteAsync(content.AsMemory(), cancellationToken).ConfigureAwait(false);
    }

    private static string NormalizeText(string text)
    {
        return text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\n", Environment.NewLine, StringComparison.Ordinal)
            .Trim();
    }

    private static string GetFirstNonEmptyLine(string text)
    {
        using var reader = new StringReader(text);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                return line.Trim();
            }
        }

        return string.Empty;
    }

    private static bool ShouldRemoveFirstLine(EpubExportOptions options, string firstLine)
    {
        return options.RemoveFirstLineWhenUsedAsTitle
            && !string.IsNullOrWhiteSpace(firstLine)
            && (options.ChapterTitleMode == EpubChapterTitleMode.FirstLine
                || (options.ChapterTitleMode == EpubChapterTitleMode.Pattern
                    && (options.ChapterTitlePattern ?? "{number:0000} - {title}").Contains("{title}", StringComparison.OrdinalIgnoreCase)));
    }

    private static string RemoveFirstNonEmptyLine(string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var lines = normalized.Split('\n').ToList();
        var index = lines.FindIndex(line => !string.IsNullOrWhiteSpace(line));
        if (index >= 0)
        {
            lines.RemoveAt(index);
        }

        return string.Join('\n', lines).Trim();
    }

    private static string ApplyChapterTitlePattern(string? pattern, ReviewChapter chapter, string firstLine, string reviewTitle)
    {
        var titleSource = string.IsNullOrWhiteSpace(firstLine) ? reviewTitle : firstLine;
        var format = string.IsNullOrWhiteSpace(pattern) ? "{number:0000} - {title}" : pattern.Trim();

        return format
            .Replace("{number:0000}", chapter.ChapterNumber.ToString("0000"), StringComparison.OrdinalIgnoreCase)
            .Replace("{number:000}", chapter.ChapterNumber.ToString("000"), StringComparison.OrdinalIgnoreCase)
            .Replace("{number:00}", chapter.ChapterNumber.ToString("00"), StringComparison.OrdinalIgnoreCase)
            .Replace("{number}", chapter.ChapterNumber.ToString(), StringComparison.OrdinalIgnoreCase)
            .Replace("{title}", titleSource, StringComparison.OrdinalIgnoreCase)
            .Replace("{reviewTitle}", reviewTitle, StringComparison.OrdinalIgnoreCase);
    }

    private static string FirstNonBlank(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return string.Empty;
    }

    private static string CleanTitle(string title, int chapterNumber)
    {
        return string.IsNullOrWhiteSpace(title) ? $"Chapter {chapterNumber:0000}" : title.Trim();
    }

    private static string SanitizeFileName(string value)
    {
        var sanitized = InvalidFileNameCharactersRegex().Replace(value.Trim(), "-");
        sanitized = WhitespaceRegex().Replace(sanitized, " ").Trim();
        return string.IsNullOrWhiteSpace(sanitized) ? "book" : sanitized;
    }

    private static async Task AppendExportLogAsync(ProjectWorkspace workspace, string message, CancellationToken cancellationToken)
    {
        var logPath = Path.Combine(workspace.RootPath, "logs", "exports.log");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        await File.AppendAllTextAsync(logPath, $"{DateTimeOffset.UtcNow:O} {message}{Environment.NewLine}", cancellationToken).ConfigureAwait(false);
    }

    [GeneratedRegex(@"[<>:""/\\|?*\x00-\x1F]")]
    private static partial Regex InvalidFileNameCharactersRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    private sealed record EpubMetadata(string Id, string Title, string Author, string Translator, string Language, string Description);

    private sealed record EpubChapterItem(int Number, string Title, string FileName, string Text);

    private sealed record EpubCover(string Path, string FileName, string MediaType);
}
