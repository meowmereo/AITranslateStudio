using AITranslateStudio.Application.PreTranslation;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Glossary;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Text;

namespace AITranslateStudio.Infrastructure.PreTranslation;

public sealed class FileSystemGlossarySuggestionStore : IGlossarySuggestionStore
{
    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Formatting = Formatting.Indented,
        ContractResolver = new CamelCasePropertyNamesContractResolver()
    };

    public async Task<IReadOnlyList<GlossarySuggestion>> LoadAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        var path = GetPath(workspace);
        if (!File.Exists(path))
        {
            return [];
        }

        var json = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        return JsonConvert.DeserializeObject<IReadOnlyList<GlossarySuggestion>>(json, JsonSettings) ?? [];
    }

    public async Task SaveAsync(ProjectWorkspace workspace, IReadOnlyList<GlossarySuggestion> suggestions, CancellationToken cancellationToken = default)
    {
        var path = GetPath(workspace);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonConvert.SerializeObject(suggestions, JsonSettings);
        await File.WriteAllTextAsync(path, json, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }

    public Task ClearAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        var path = GetPath(workspace);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private static string GetPath(ProjectWorkspace workspace)
    {
        return Path.Combine(workspace.RootPath, "work", "glossary-builder", "suggestions.json");
    }
}
