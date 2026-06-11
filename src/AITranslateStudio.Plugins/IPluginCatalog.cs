namespace AITranslateStudio.Plugins;

public interface IPluginCatalog
{
    Task<IReadOnlyList<PluginDescriptor>> LoadAsync(string pluginsDirectory, CancellationToken cancellationToken = default);
}
