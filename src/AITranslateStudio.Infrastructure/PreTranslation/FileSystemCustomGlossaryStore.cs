using AITranslateStudio.Application.PreTranslation;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Glossary;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Text;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.PreTranslation;

public sealed partial class FileSystemCustomGlossaryStore : ICustomGlossaryStore
{
    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Formatting = Formatting.Indented,
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    public async Task<IReadOnlyList<CustomGlossary>> LoadAllAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        var root = GetRoot(workspace);
        if (!Directory.Exists(root))
        {
            return [];
        }

        var glossaries = new List<CustomGlossary>();
        foreach (var path in Directory.EnumerateFiles(root, "*.json").OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var json = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
            var glossary = JsonConvert.DeserializeObject<CustomGlossary>(json, JsonSettings);
            if (glossary is not null)
            {
                glossaries.Add(glossary);
            }
        }

        return glossaries.OrderBy(glossary => glossary.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public async Task<CustomGlossary?> LoadAsync(ProjectWorkspace workspace, string glossaryId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(glossaryId))
        {
            return null;
        }

        var path = GetPath(workspace, glossaryId);
        if (!File.Exists(path))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        return JsonConvert.DeserializeObject<CustomGlossary>(json, JsonSettings);
    }

    public async Task<CustomGlossary> SaveAsync(ProjectWorkspace workspace, CustomGlossary glossary, CancellationToken cancellationToken = default)
    {
        var normalized = glossary with
        {
            Id = string.IsNullOrWhiteSpace(glossary.Id) ? Guid.NewGuid().ToString("N") : glossary.Id.Trim(),
            ProjectId = string.IsNullOrWhiteSpace(glossary.ProjectId) ? workspace.Metadata.Id.ToString("N") : glossary.ProjectId.Trim(),
            Name = string.IsNullOrWhiteSpace(glossary.Name) ? "Custom Glossary" : glossary.Name.Trim(),
            Entries = glossary.Entries
                .Where(entry => !string.IsNullOrWhiteSpace(entry.RawText))
                .Select(entry => entry with
                {
                    Id = string.IsNullOrWhiteSpace(entry.Id) ? Guid.NewGuid().ToString("N") : entry.Id.Trim(),
                    RawText = entry.RawText.Trim(),
                    TargetText = entry.TargetText.Trim(),
                    Tag = NormalizeTag(entry.Tag),
                    Priority = Math.Max(0, entry.Priority),
                    OccurrenceCount = Math.Max(0, entry.OccurrenceCount),
                    Note = string.IsNullOrWhiteSpace(entry.Note) ? null : entry.Note.Trim(),
                    CreatedFromSuggestionId = string.IsNullOrWhiteSpace(entry.CreatedFromSuggestionId) ? null : entry.CreatedFromSuggestionId.Trim(),
                    SampleContexts = entry.SampleContexts
                        .Where(context => !string.IsNullOrWhiteSpace(context))
                        .Select(context => context.Trim())
                        .Distinct(StringComparer.Ordinal)
                        .ToArray()
                })
                .ToArray(),
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        var path = GetPath(workspace, normalized.Id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonConvert.SerializeObject(normalized, JsonSettings);
        await File.WriteAllTextAsync(path, json, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        return normalized;
    }

    public Task DeleteAsync(ProjectWorkspace workspace, string glossaryId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(glossaryId))
        {
            return Task.CompletedTask;
        }

        var path = GetPath(workspace, glossaryId);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private static string GetRoot(ProjectWorkspace workspace)
    {
        return Path.Combine(workspace.RootPath, "work", "custom-glossaries");
    }

    private static string GetPath(ProjectWorkspace workspace, string glossaryId)
    {
        return Path.Combine(GetRoot(workspace), $"{SanitizeFileName(glossaryId)}.json");
    }

    private static string NormalizeTag(string value)
    {
        var normalized = TagCharactersRegex().Replace(value.Trim(), string.Empty);
        return string.IsNullOrWhiteSpace(normalized) ? "term" : normalized;
    }

    private static string SanitizeFileName(string value)
    {
        var sanitized = FileNameCharactersRegex().Replace(value.Trim(), "-");
        return string.IsNullOrWhiteSpace(sanitized) ? Guid.NewGuid().ToString("N") : sanitized;
    }

    [GeneratedRegex(@"[^A-Za-z0-9_-]")]
    private static partial Regex TagCharactersRegex();

    [GeneratedRegex(@"[<>:""/\\|?*\x00-\x1F]")]
    private static partial Regex FileNameCharactersRegex();
}
