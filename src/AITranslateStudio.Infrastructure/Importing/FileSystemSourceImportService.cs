using AITranslateStudio.Application.Importing;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SevenZipExtractor;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.Importing;

public sealed partial class FileSystemSourceImportService : ISourceImportService
{
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt",
        ".md",
        ".markdown"
    };

    private static readonly HashSet<string> DocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".docx",
        ".epub"
    };

    private static readonly HashSet<string> ArchiveExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".zip",
        ".7z"
    };

    public async Task<ImportResult> ImportAsync(ImportSourceRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Workspace);

        if (request.SourcePaths.Count == 0)
        {
            return new ImportResult([], []);
        }

        var projectRoot = request.Workspace.RootPath;
        var chaptersRoot = Path.Combine(projectRoot, "source", "chapters");
        var originalsRoot = Path.Combine(projectRoot, "source", "original_import");
        var importCacheRoot = Path.Combine(projectRoot, "work", "cache", "imports");

        Directory.CreateDirectory(chaptersRoot);
        Directory.CreateDirectory(originalsRoot);
        Directory.CreateDirectory(importCacheRoot);

        var session = new ImportSession(GetNextChapterNumber(chaptersRoot));

        foreach (var sourcePath in request.SourcePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Directory.Exists(sourcePath))
            {
                await ImportDirectoryAsync(sourcePath, chaptersRoot, originalsRoot, importCacheRoot, session, cancellationToken)
                    .ConfigureAwait(false);
                continue;
            }

            if (File.Exists(sourcePath))
            {
                await ImportFileAsync(sourcePath, chaptersRoot, originalsRoot, importCacheRoot, session, cancellationToken)
                    .ConfigureAwait(false);
                continue;
            }

            session.Skipped.Add(new SkippedImportItem(sourcePath, "Path does not exist."));
        }

        return new ImportResult(session.Imported, session.Skipped);
    }

    private static async Task ImportDirectoryAsync(
        string directoryPath,
        string chaptersRoot,
        string originalsRoot,
        string importCacheRoot,
        ImportSession session,
        CancellationToken cancellationToken)
    {
        foreach (var filePath in Directory.EnumerateFiles(directoryPath, "*", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();

            await ImportFileAsync(filePath, chaptersRoot, originalsRoot, importCacheRoot, session, cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private static async Task ImportFileAsync(
        string filePath,
        string chaptersRoot,
        string originalsRoot,
        string importCacheRoot,
        ImportSession session,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(filePath);

        if (ArchiveExtensions.Contains(extension))
        {
            var originalPath = CopyOriginal(filePath, originalsRoot);
            await ImportArchiveAsync(filePath, originalPath, chaptersRoot, importCacheRoot, session, cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        if (!IsSupportedContentExtension(extension))
        {
            session.Skipped.Add(new SkippedImportItem(filePath, "Unsupported file type."));
            return;
        }

        var preservedOriginalPath = CopyOriginal(filePath, originalsRoot);
        await using var stream = File.OpenRead(filePath);
        await ImportContentStreamAsync(stream, filePath, preservedOriginalPath, chaptersRoot, session, cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task ImportArchiveAsync(
        string archivePath,
        string preservedArchivePath,
        string chaptersRoot,
        string importCacheRoot,
        ImportSession session,
        CancellationToken cancellationToken)
    {
        var extractionRoot = Path.Combine(importCacheRoot, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(extractionRoot);

        try
        {
            using var archive = new ArchiveFile(archivePath, GetSevenZipLibraryPath());

            foreach (var entry in archive.Entries.Where(entry => !entry.IsFolder))
            {
                var extension = Path.GetExtension(entry.FileName);

                if (!IsSupportedContentExtension(extension))
                {
                    session.Skipped.Add(new SkippedImportItem($"{archivePath}:{entry.FileName}", "Unsupported archive entry type."));
                }
            }

            archive.Extract(entry => GetArchiveExtractionPath(extractionRoot, entry), password: null);

            foreach (var entry in archive.Entries.Where(entry => !entry.IsFolder).OrderBy(entry => entry.FileName, StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!IsSupportedContentExtension(Path.GetExtension(entry.FileName)))
                {
                    continue;
                }

                var extractedPath = GetArchiveExtractionPath(extractionRoot, entry);

                if (!File.Exists(extractedPath))
                {
                    session.Skipped.Add(new SkippedImportItem($"{archivePath}:{entry.FileName}", "Archive entry was not extracted."));
                    continue;
                }

                await using var stream = File.OpenRead(extractedPath);
                await ImportContentStreamAsync(stream, entry.FileName, preservedArchivePath, chaptersRoot, session, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            session.Skipped.Add(new SkippedImportItem(archivePath, ex.Message));
        }
        finally
        {
            TryDeleteDirectory(extractionRoot);
        }
    }

    private static async Task ImportContentStreamAsync(
        Stream sourceStream,
        string displayName,
        string originalSourcePath,
        string chaptersRoot,
        ImportSession session,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(displayName);
        string text;

        try
        {
            if (TextExtensions.Contains(extension))
            {
                text = await ReadTextAsync(sourceStream, cancellationToken).ConfigureAwait(false);
            }
            else if (string.Equals(extension, ".docx", StringComparison.OrdinalIgnoreCase))
            {
                text = ReadDocx(sourceStream);
            }
            else if (string.Equals(extension, ".epub", StringComparison.OrdinalIgnoreCase))
            {
                text = await ReadEpubAsync(sourceStream, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                session.Skipped.Add(new SkippedImportItem(displayName, "Unsupported file type."));
                return;
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or OpenXmlPackageException)
        {
            session.Skipped.Add(new SkippedImportItem(displayName, ex.Message));
            return;
        }

        var normalizedText = NormalizeText(text);

        if (string.IsNullOrWhiteSpace(normalizedText))
        {
            session.Skipped.Add(new SkippedImportItem(displayName, "Imported text is empty."));
            return;
        }

        var chapterNumber = session.NextChapterNumber++;
        var chapterPath = Path.Combine(chaptersRoot, $"{chapterNumber:0000}.txt");
        await File.WriteAllTextAsync(chapterPath, normalizedText, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);

        session.Imported.Add(new ImportedChapterInfo(
            chapterNumber,
            chapterPath,
            originalSourcePath,
            Path.GetFileName(displayName),
            normalizedText.Length));
    }

    private static async Task<string> ReadTextAsync(Stream sourceStream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(sourceStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var text = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);

        if (text.Length > 0 && text[0] == '\uFEFF')
        {
            text = text[1..];
        }

        return text;
    }

    private static string ReadDocx(Stream sourceStream)
    {
        using var document = WordprocessingDocument.Open(sourceStream, false);
        var body = document.MainDocumentPart?.Document?.Body;

        if (body is null)
        {
            return string.Empty;
        }

        return string.Join(
            Environment.NewLine + Environment.NewLine,
            body.Descendants<Paragraph>()
                .Select(paragraph => paragraph.InnerText)
                .Where(text => !string.IsNullOrWhiteSpace(text)));
    }

    private static async Task<string> ReadEpubAsync(Stream sourceStream, CancellationToken cancellationToken)
    {
        using var archive = new ZipArchive(sourceStream, ZipArchiveMode.Read, leaveOpen: true);
        var builder = new StringBuilder();

        foreach (var entry in archive.Entries
                     .Where(entry => IsEpubTextEntry(entry.FullName))
                     .OrderBy(entry => entry.FullName, StringComparer.OrdinalIgnoreCase))
        {
            await using var entryStream = entry.Open();
            using var reader = new StreamReader(entryStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var content = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);

            if (builder.Length > 0)
            {
                builder.AppendLine();
                builder.AppendLine();
            }

            builder.Append(IsHtmlEntry(entry.FullName) ? StripHtml(content) : content);
        }

        return builder.ToString();
    }

    private static string NormalizeText(string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Trim();

        return normalized.Replace("\n", Environment.NewLine, StringComparison.Ordinal);
    }

    private static string StripHtml(string html)
    {
        var withoutScripts = ScriptOrStyleRegex().Replace(html, string.Empty);
        var withLineBreaks = BlockBreakRegex().Replace(withoutScripts, "\n");
        var withoutTags = HtmlTagRegex().Replace(withLineBreaks, string.Empty);

        return WebUtility.HtmlDecode(withoutTags);
    }

    private static bool IsSupportedContentExtension(string extension)
    {
        return TextExtensions.Contains(extension) || DocumentExtensions.Contains(extension);
    }

    private static bool IsEpubTextEntry(string path)
    {
        return IsHtmlEntry(path) || string.Equals(Path.GetExtension(path), ".txt", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsHtmlEntry(string path)
    {
        var extension = Path.GetExtension(path);

        return string.Equals(extension, ".xhtml", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".html", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".htm", StringComparison.OrdinalIgnoreCase);
    }

    private static int GetNextChapterNumber(string chaptersRoot)
    {
        var maxChapterNumber = Directory.EnumerateFiles(chaptersRoot, "*.txt")
            .Select(path => int.TryParse(Path.GetFileNameWithoutExtension(path), out var number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max();

        return maxChapterNumber + 1;
    }

    private static string CopyOriginal(string sourcePath, string originalsRoot)
    {
        var fileName = GetUniqueFileName(originalsRoot, Path.GetFileName(sourcePath));
        var destinationPath = Path.Combine(originalsRoot, fileName);
        File.Copy(sourcePath, destinationPath, overwrite: false);
        return destinationPath;
    }

    private static string GetUniqueFileName(string directoryPath, string fileName)
    {
        var safeName = string.Join("_", fileName.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        var extension = Path.GetExtension(safeName);
        var name = Path.GetFileNameWithoutExtension(safeName);
        var candidate = safeName;
        var index = 1;

        while (File.Exists(Path.Combine(directoryPath, candidate)))
        {
            candidate = $"{name}_{index}{extension}";
            index++;
        }

        return candidate;
    }

    private static string GetSevenZipLibraryPath()
    {
        var rootLibraryPath = Path.Combine(AppContext.BaseDirectory, "7z.dll");

        if (File.Exists(rootLibraryPath))
        {
            return rootLibraryPath;
        }

        var architectureFolder = Environment.Is64BitProcess ? "x64" : "x86";
        var libraryPath = Path.Combine(AppContext.BaseDirectory, architectureFolder, "7z.dll");

        if (File.Exists(libraryPath))
        {
            return libraryPath;
        }

        throw new FileNotFoundException("7z.dll was not found in the application output directory.");
    }

    private static string GetArchiveExtractionPath(string extractionRoot, Entry entry)
    {
        var parts = entry.FileName
            .Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries)
            .Where(part => part is not "." and not "..")
            .Select(part => string.Join("_", part.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)));

        var relativePath = Path.Combine(parts.ToArray());

        if (string.IsNullOrWhiteSpace(relativePath))
        {
            relativePath = Guid.NewGuid().ToString("N");
        }

        var destinationPath = Path.GetFullPath(Path.Combine(extractionRoot, relativePath));
        var extractionRootPath = Path.GetFullPath(extractionRoot);

        if (!destinationPath.StartsWith(extractionRootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Archive entry path is outside the extraction directory.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        return destinationPath;
    }

    private static void TryDeleteDirectory(string directoryPath)
    {
        try
        {
            if (Directory.Exists(directoryPath))
            {
                Directory.Delete(directoryPath, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    [GeneratedRegex("<(script|style)[^>]*>.*?</\\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ScriptOrStyleRegex();

    [GeneratedRegex("</(p|div|br|h[1-6]|li|tr)>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockBreakRegex();

    [GeneratedRegex("<[^>]+>", RegexOptions.IgnoreCase)]
    private static partial Regex HtmlTagRegex();

    private sealed class ImportSession(int nextChapterNumber)
    {
        public int NextChapterNumber { get; set; } = nextChapterNumber;

        public List<ImportedChapterInfo> Imported { get; } = [];

        public List<SkippedImportItem> Skipped { get; } = [];
    }
}
