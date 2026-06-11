using AITranslateStudio.Plugins;
using FluentAssertions;

namespace AITranslateStudio.Tests.Plugins;

public sealed class FileSystemPluginCatalogTests
{
    [Fact]
    public async Task LoadAsync_Should_ReadValidPluginManifests()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "plugins");

        try
        {
            var pluginDirectory = Path.Combine(root, "sample");
            Directory.CreateDirectory(pluginDirectory);
            await File.WriteAllTextAsync(Path.Combine(pluginDirectory, "plugin.json"), """
            {
              "id": "sample.plugin",
              "name": "Sample Plugin",
              "version": "1.2.3",
              "enabled": false
            }
            """);

            var catalog = new FileSystemPluginCatalog();
            var plugins = await catalog.LoadAsync(root);

            plugins.Should().ContainSingle();
            plugins[0].Id.Should().Be("sample.plugin");
            plugins[0].Name.Should().Be("Sample Plugin");
            plugins[0].Version.Should().Be("1.2.3");
            plugins[0].IsEnabled.Should().BeFalse();
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
