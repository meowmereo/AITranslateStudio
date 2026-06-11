namespace AITranslateStudio.Plugins;

public sealed record PluginDescriptor(
    string Id,
    string Name,
    string Version,
    string DirectoryPath,
    bool IsEnabled);
