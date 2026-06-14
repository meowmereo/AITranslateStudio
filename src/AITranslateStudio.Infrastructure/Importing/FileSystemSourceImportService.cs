using AITranslateStudio.Application.Importing;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SevenZipExtractor;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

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

    private static readonly HashSet<string> ProjectOwnedRootDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "assets",
        "dictionaries",
        "exports",
        "logs",
        "reviews",
        "source",
        "translations",
        "work"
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
                await ImportDirectoryAsync(sourcePath, projectRoot, chaptersRoot, originalsRoot, importCacheRoot, session, cancellationToken)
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
        string projectRoot,
        string chaptersRoot,
        string originalsRoot,
        string importCacheRoot,
        ImportSession session,
        CancellationToken cancellationToken)
    {
        var pendingDirectories = new Stack<string>();
        pendingDirectories.Push(directoryPath);

        while (pendingDirectories.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var currentDirectory = pendingDirectories.Pop();
            string[] filePaths;
            string[] childDirectories;

            try
            {
                filePaths = Directory.GetFiles(currentDirectory)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                childDirectories = Directory.GetDirectories(currentDirectory)
                    .OrderByDescending(path => path, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                session.Skipped.Add(new SkippedImportItem(currentDirectory, ex.Message));
                continue;
            }

            foreach (var childDirectory in childDirectories)
            {
                if (!IsProjectOwnedPath(projectRoot, childDirectory))
                {
                    pendingDirectories.Push(childDirectory);
                }
            }

            foreach (var filePath in filePaths)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (IsProjectOwnedPath(projectRoot, filePath))
                {
                    continue;
                }

                await ImportFileAsync(filePath, chaptersRoot, originalsRoot, importCacheRoot, session, cancellationToken)
                    .ConfigureAwait(false);
            }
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
            try
            {
                var originalPath = CopyOriginal(filePath, originalsRoot);
                await ImportArchiveAsync(filePath, originalPath, chaptersRoot, importCacheRoot, session, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                session.Skipped.Add(new SkippedImportItem(filePath, ex.Message));
            }

            return;
        }

        if (!IsSupportedContentExtension(extension))
        {
            session.Skipped.Add(new SkippedImportItem(filePath, "Unsupported file type."));
            return;
        }

        try
        {
            var preservedOriginalPath = CopyOriginal(filePath, originalsRoot);
            await using var stream = File.OpenRead(filePath);
            await ImportContentStreamAsync(stream, filePath, preservedOriginalPath, chaptersRoot, session, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            session.Skipped.Add(new SkippedImportItem(filePath, ex.Message));
        }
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
                var epubDocuments = await ReadEpubDocumentsAsync(sourceStream, cancellationToken).ConfigureAwait(false);
                if (epubDocuments.Count == 0)
                {
                    session.Skipped.Add(new SkippedImportItem(displayName, "Imported EPUB text is empty."));
                    return;
                }

                foreach (var document in epubDocuments)
                {
                    await WriteImportedChapterAsync(
                        document.Text,
                        document.DisplayName,
                        originalSourcePath,
                        chaptersRoot,
                        session,
                        cancellationToken).ConfigureAwait(false);
                }

                return;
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

        await WriteImportedChapterAsync(text, displayName, originalSourcePath, chaptersRoot, session, cancellationToken)
            .ConfigureAwait(false);
    }

    private static async Task WriteImportedChapterAsync(
        string text,
        string displayName,
        string originalSourcePath,
        string chaptersRoot,
        ImportSession session,
        CancellationToken cancellationToken)
    {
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

    private static async Task<IReadOnlyList<EpubTextDocument>> ReadEpubDocumentsAsync(Stream sourceStream, CancellationToken cancellationToken)
    {
        using var archive = new ZipArchive(sourceStream, ZipArchiveMode.Read, leaveOpen: true);
        var documents = new List<EpubTextDocument>();
        var orderedEntries = ResolveEpubReadingOrder(archive);

        foreach (var entry in orderedEntries)
        {
            await using var entryStream = entry.Open();
            using var reader = new StreamReader(entryStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var content = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
            var text = IsHtmlEntry(entry.FullName) ? StripHtml(content) : content;

            if (!string.IsNullOrWhiteSpace(text))
            {
                documents.Add(new EpubTextDocument(entry.FullName, text));
            }
        }

        return documents;
    }

    private static IReadOnlyList<ZipArchiveEntry> ResolveEpubReadingOrder(ZipArchive archive)
    {
        var packagePath = ResolveEpubPackagePath(archive);
        if (!string.IsNullOrWhiteSpace(packagePath))
        {
            var packageEntry = archive.GetEntry(packagePath);
            if (packageEntry is not null)
            {
                var spineEntries = ResolveEpubSpineEntries(archive, packageEntry, packagePath);
                if (spineEntries.Count > 0)
                {
                    return spineEntries;
                }
            }
        }

        return archive.Entries
            .Where(entry => IsEpubTextEntry(entry.FullName) && !IsLikelyEpubUtilityEntry(entry.FullName))
            .OrderBy(entry => entry.FullName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string? ResolveEpubPackagePath(ZipArchive archive)
    {
        var containerEntry = archive.GetEntry("META-INF/container.xml");
        if (containerEntry is null)
        {
            return null;
        }

        try
        {
            using var stream = containerEntry.Open();
            var document = XDocument.Load(stream);
            XNamespace containerNamespace = "urn:oasis:names:tc:opendocument:xmlns:container";
            return document
                .Descendants(containerNamespace + "rootfile")
                .Select(element => element.Attribute("full-path")?.Value)
                .FirstOrDefault(path => !string.IsNullOrWhiteSpace(path));
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or System.Xml.XmlException)
        {
            return null;
        }
    }

    private static IReadOnlyList<ZipArchiveEntry> ResolveEpubSpineEntries(ZipArchive archive, ZipArchiveEntry packageEntry, string packagePath)
    {
        try
        {
            using var stream = packageEntry.Open();
            var document = XDocument.Load(stream);
            XNamespace opfNamespace = "http://www.idpf.org/2007/opf";
            var packageDirectory = Path.GetDirectoryName(packagePath)?.Replace('\\', '/') ?? string.Empty;
            var manifest = document
                .Descendants(opfNamespace + "item")
                .Select(item => new
                {
                    Id = item.Attribute("id")?.Value ?? string.Empty,
                    Href = item.Attribute("href")?.Value ?? string.Empty,
                    MediaType = item.Attribute("media-type")?.Value ?? string.Empty,
                    Properties = item.Attribute("properties")?.Value ?? string.Empty
                })
                .Where(item => !string.IsNullOrWhiteSpace(item.Id) && !string.IsNullOrWhiteSpace(item.Href))
                .ToDictionary(item => item.Id, StringComparer.Ordinal);

            var entries = new List<ZipArchiveEntry>();
            foreach (var itemRef in document.Descendants(opfNamespace + "itemref"))
            {
                if (string.Equals(itemRef.Attribute("linear")?.Value, "no", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var idref = itemRef.Attribute("idref")?.Value;
                if (string.IsNullOrWhiteSpace(idref) || !manifest.TryGetValue(idref, out var item))
                {
                    continue;
                }

                if (item.Properties.Contains("nav", StringComparison.OrdinalIgnoreCase) || item.Properties.Contains("cover-image", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!IsEpubTextMediaType(item.MediaType) && !IsEpubTextEntry(item.Href))
                {
                    continue;
                }

                var entryPath = CombineEpubPath(packageDirectory, WebUtility.UrlDecode(item.Href));
                var entry = archive.GetEntry(entryPath);
                if (entry is not null && IsEpubTextEntry(entry.FullName))
                {
                    entries.Add(entry);
                }
            }

            return entries;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or System.Xml.XmlException)
        {
            return [];
        }
    }

    private static string CombineEpubPath(string directory, string href)
    {
        var parts = (string.IsNullOrWhiteSpace(directory) ? href : $"{directory}/{href}")
            .Split('/', StringSplitOptions.RemoveEmptyEntries);
        var stack = new List<string>();
        foreach (var part in parts)
        {
            if (part == ".")
            {
                continue;
            }

            if (part == "..")
            {
                if (stack.Count > 0)
                {
                    stack.RemoveAt(stack.Count - 1);
                }

                continue;
            }

            stack.Add(part);
        }

        return string.Join('/', stack);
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

    private static bool IsEpubTextMediaType(string mediaType)
    {
        return string.Equals(mediaType, "application/xhtml+xml", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mediaType, "text/html", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mediaType, "text/plain", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLikelyEpubUtilityEntry(string path)
    {
        var fileName = Path.GetFileNameWithoutExtension(path);
        var extension = Path.GetExtension(path);
        return string.Equals(extension, ".opf", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".ncx", StringComparison.OrdinalIgnoreCase)
            || string.Equals(fileName, "nav", StringComparison.OrdinalIgnoreCase)
            || string.Equals(fileName, "toc", StringComparison.OrdinalIgnoreCase)
            || string.Equals(fileName, "cover", StringComparison.OrdinalIgnoreCase);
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

        if (!IsPathInsideDirectory(extractionRootPath, destinationPath))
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

    private static bool IsProjectOwnedPath(string projectRoot, string path)
    {
        var fullProjectRoot = Path.GetFullPath(projectRoot);
        var fullPath = Path.GetFullPath(path);

        if (!IsPathInsideDirectory(fullProjectRoot, fullPath))
        {
            return false;
        }

        var relativePath = Path.GetRelativePath(fullProjectRoot, fullPath);
        if (relativePath.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relativePath))
        {
            return false;
        }

        var firstSegment = relativePath
            .Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault();

        return firstSegment is not null && ProjectOwnedRootDirectories.Contains(firstSegment);
    }

    private static bool IsPathInsideDirectory(string rootPath, string candidatePath)
    {
        var normalizedRoot = Path.GetFullPath(rootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var normalizedCandidate = Path.GetFullPath(candidatePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        return string.Equals(normalizedRoot, normalizedCandidate, StringComparison.OrdinalIgnoreCase)
            || normalizedCandidate.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || normalizedCandidate.StartsWith(normalizedRoot + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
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

    private sealed record EpubTextDocument(string DisplayName, string Text);
}
