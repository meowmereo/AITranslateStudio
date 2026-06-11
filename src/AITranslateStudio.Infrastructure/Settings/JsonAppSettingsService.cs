using AITranslateStudio.Application.Settings;
using Newtonsoft.Json;

namespace AITranslateStudio.Infrastructure.Settings;

internal sealed class JsonAppSettingsService : IAppSettingsService
{
    private static readonly JsonSerializerSettings SerializerSettings = new()
    {
        Formatting = Formatting.Indented
    };

    private readonly string _settingsPath;

    public JsonAppSettingsService()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _settingsPath = Path.Combine(appDataPath, "AITranslateStudio", "settings.json");
    }

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_settingsPath))
        {
            return new AppSettings();
        }

        var json = await File.ReadAllTextAsync(_settingsPath, cancellationToken).ConfigureAwait(false);
        return JsonConvert.DeserializeObject<AppSettings>(json) ?? new AppSettings();
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
        var json = JsonConvert.SerializeObject(settings, SerializerSettings);
        await File.WriteAllTextAsync(_settingsPath, json, cancellationToken).ConfigureAwait(false);
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        await SaveAsync(new AppSettings(), cancellationToken).ConfigureAwait(false);
    }
}
