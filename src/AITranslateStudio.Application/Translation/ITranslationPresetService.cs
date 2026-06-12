using AITranslateStudio.Core.Translation;

namespace AITranslateStudio.Application.Translation;

public interface ITranslationPresetService
{
    Task<IReadOnlyList<TranslationPreset>> LoadPresetsAsync(CancellationToken cancellationToken = default);

    Task<TranslationPreset> SavePresetAsync(TranslationPreset preset, CancellationToken cancellationToken = default);

    Task DeletePresetAsync(Guid presetId, CancellationToken cancellationToken = default);
}
