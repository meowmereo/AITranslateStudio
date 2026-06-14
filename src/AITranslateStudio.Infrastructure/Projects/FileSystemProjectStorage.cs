using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Projects;
using Microsoft.Data.Sqlite;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.Projects;

public sealed partial class FileSystemProjectStorage : IProjectStorage
{
    private const string ProjectExtension = ".ntproj";
    private const string ProjectFileName = "project.json";
    private const string ProjectDatabaseName = "project.db";

    private static readonly string[] ProjectDirectories =
    [
        "source",
        "source/chapters",
        "source/original_import",
        "work",
        "work/segments",
        "work/protected",
        "work/cache",
        "translations",
        "translations/raw",
        "translations/polished",
        "translations/final",
        "dictionaries",
        "reviews",
        "reviews/patches",
        "reviews/reports",
        "exports",
        "exports/txt",
        "exports/epub",
        "assets",
        "logs"
    ];

    private static readonly string[] DictionaryFiles =
    [
        "names.tsv",
        "terms.tsv",
        "titles.tsv",
        "places.tsv",
        "factions.tsv",
        "pronouns.tsv"
    ];

    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Formatting = Formatting.Indented,
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    public async Task<ProjectWorkspace> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ArgumentException("Project title is required.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.ParentDirectory))
        {
            throw new ArgumentException("Project parent directory is required.", nameof(request));
        }

        var parentDirectory = Path.GetFullPath(request.ParentDirectory);
        Directory.CreateDirectory(parentDirectory);

        var projectDirectoryName = EnsureProjectExtension(SanitizeFileName(request.Title));
        var projectRoot = Path.Combine(parentDirectory, projectDirectoryName);

        if (Directory.Exists(projectRoot))
        {
            throw new InvalidOperationException($"Project folder already exists: {projectRoot}");
        }

        Directory.CreateDirectory(projectRoot);

        try
        {
            CreateProjectDirectories(projectRoot);
            await EnsureDictionaryFilesAsync(projectRoot, cancellationToken).ConfigureAwait(false);

            var now = DateTimeOffset.UtcNow;
            var metadata = new ProjectMetadata
            {
                Id = Guid.NewGuid(),
                Title = request.Title.Trim(),
                Author = NormalizeOptional(request.Author, "Unknown"),
                Translator = NormalizeOptional(request.Translator),
                SourceLanguage = NormalizeOptional(request.SourceLanguage, "zh-CN"),
                TargetLanguage = NormalizeOptional(request.TargetLanguage, "vi-VN"),
                Description = NormalizeOptional(request.Description),
                CoverImage = "assets/cover.jpg",
                CreatedAtUtc = now,
                LastModifiedAtUtc = now
            };

            var workspace = new ProjectWorkspace(projectRoot, metadata);
            await SaveAsync(workspace, cancellationToken).ConfigureAwait(false);
            await EnsureProjectDatabaseAsync(projectRoot, cancellationToken).ConfigureAwait(false);
            return workspace;
        }
        catch
        {
            TryDeleteDirectory(projectRoot);
            throw;
        }
    }

    public async Task<ProjectWorkspace> OpenAsync(string projectPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(projectPath))
        {
            throw new ArgumentException("Project path is required.", nameof(projectPath));
        }

        var projectRoot = ResolveProjectRoot(projectPath);
        var projectFilePath = Path.Combine(projectRoot, ProjectFileName);

        if (!File.Exists(projectFilePath))
        {
            throw new FileNotFoundException("Project metadata file was not found.", projectFilePath);
        }

        var json = await File.ReadAllTextAsync(projectFilePath, cancellationToken).ConfigureAwait(false);
        var metadata = JsonConvert.DeserializeObject<ProjectMetadata>(json, JsonSettings)
            ?? throw new InvalidOperationException("Project metadata is invalid.");

        CreateProjectDirectories(projectRoot);
        await EnsureDictionaryFilesAsync(projectRoot, cancellationToken).ConfigureAwait(false);
        await EnsureProjectDatabaseAsync(projectRoot, cancellationToken).ConfigureAwait(false);

        return new ProjectWorkspace(projectRoot, metadata);
    }

    public async Task SaveAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(workspace.RootPath);

        var metadata = workspace.Metadata with
        {
            LastModifiedAtUtc = DateTimeOffset.UtcNow
        };

        var json = JsonConvert.SerializeObject(metadata, JsonSettings);
        var projectFilePath = Path.Combine(workspace.RootPath, ProjectFileName);
        await File.WriteAllTextAsync(projectFilePath, json, cancellationToken).ConfigureAwait(false);
    }

    private static string ResolveProjectRoot(string projectPath)
    {
        var fullPath = Path.GetFullPath(projectPath);

        if (File.Exists(fullPath) && string.Equals(Path.GetFileName(fullPath), ProjectFileName, StringComparison.OrdinalIgnoreCase))
        {
            return Path.GetDirectoryName(fullPath)!;
        }

        return fullPath;
    }

    private static void CreateProjectDirectories(string projectRoot)
    {
        foreach (var relativeDirectory in ProjectDirectories)
        {
            Directory.CreateDirectory(Path.Combine(projectRoot, relativeDirectory));
        }
    }

    private static async Task EnsureDictionaryFilesAsync(string projectRoot, CancellationToken cancellationToken)
    {
        const string header = "source\ttarget\ttype\tlockMode\tpriority\tenabled\tnote";
        var dictionaryRoot = Path.Combine(projectRoot, "dictionaries");

        foreach (var fileName in DictionaryFiles)
        {
            var path = Path.Combine(dictionaryRoot, fileName);
            if (File.Exists(path))
            {
                continue;
            }

            await File.WriteAllTextAsync(path, header + Environment.NewLine, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task EnsureProjectDatabaseAsync(string projectRoot, CancellationToken cancellationToken)
    {
        var databasePath = Path.Combine(projectRoot, ProjectDatabaseName);
        if (File.Exists(databasePath))
        {
            return;
        }

        await CreateProjectDatabaseAsync(projectRoot, cancellationToken).ConfigureAwait(false);
    }

    private static async Task CreateProjectDatabaseAsync(string projectRoot, CancellationToken cancellationToken)
    {
        var databasePath = Path.Combine(projectRoot, ProjectDatabaseName);
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Pooling = false
        }.ToString();

        await using (var connection = new SqliteConnection(connectionString))
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA user_version = 1;";
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private static string EnsureProjectExtension(string directoryName)
    {
        return directoryName.EndsWith(ProjectExtension, StringComparison.OrdinalIgnoreCase)
            ? directoryName
            : directoryName + ProjectExtension;
    }

    private static string SanitizeFileName(string value)
    {
        var sanitized = InvalidFileNameCharactersRegex().Replace(value.Trim(), "-");
        sanitized = WhitespaceRegex().Replace(sanitized, " ").Trim();
        return string.IsNullOrWhiteSpace(sanitized) ? "Untitled" : sanitized;
    }

    private static string NormalizeOptional(string? value, string fallback = "")
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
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

    [GeneratedRegex(@"[<>:""/\\|?*\x00-\x1F]")]
    private static partial Regex InvalidFileNameCharactersRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
