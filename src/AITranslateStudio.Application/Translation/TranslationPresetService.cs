using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core.Translation;

namespace AITranslateStudio.Application.Translation;

public sealed class TranslationPresetService : ITranslationPresetService
{
    private readonly IAppSettingsService _settingsService;

    public TranslationPresetService(IAppSettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    public async Task<IReadOnlyList<TranslationPreset>> LoadPresetsAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        return settings.TranslationPresets;
    }

    public async Task<TranslationPreset> SavePresetAsync(TranslationPreset preset, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(preset.Name))
        {
            throw new ArgumentException("Preset name is required.", nameof(preset));
        }

        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var presets = settings.TranslationPresets
            .Where(existing => existing.Id != preset.Id)
            .Append(preset with { Name = preset.Name.Trim() })
            .OrderBy(existing => existing.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        await _settingsService.SaveAsync(settings with { TranslationPresets = presets }, cancellationToken).ConfigureAwait(false);
        return preset;
    }

    public async Task DeletePresetAsync(Guid presetId, CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var presets = settings.TranslationPresets
            .Where(existing => existing.Id != presetId)
            .ToList();

        await _settingsService.SaveAsync(settings with { TranslationPresets = presets }, cancellationToken).ConfigureAwait(false);
    }
}
