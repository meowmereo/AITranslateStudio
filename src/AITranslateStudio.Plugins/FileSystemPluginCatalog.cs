using Newtonsoft.Json.Linq;

namespace AITranslateStudio.Plugins;

public sealed class FileSystemPluginCatalog : IPluginCatalog
{
    public async Task<IReadOnlyList<PluginDescriptor>> LoadAsync(string pluginsDirectory, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pluginsDirectory) || !Directory.Exists(pluginsDirectory))
        {
            return [];
        }

        var descriptors = new List<PluginDescriptor>();

        foreach (var directory in Directory.EnumerateDirectories(pluginsDirectory).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var manifestPath = Path.Combine(directory, "plugin.json");
            if (!File.Exists(manifestPath))
            {
                continue;
            }

            var json = await File.ReadAllTextAsync(manifestPath, cancellationToken).ConfigureAwait(false);
            var manifest = JObject.Parse(json);
            var id = manifest.Value<string>("id")?.Trim();
            var name = manifest.Value<string>("name")?.Trim();
            var version = manifest.Value<string>("version")?.Trim();

            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(version))
            {
                continue;
            }

            descriptors.Add(new PluginDescriptor(
                id,
                name,
                version,
                directory,
                manifest.Value<bool?>("enabled") ?? true));
        }

        return descriptors;
    }
}
