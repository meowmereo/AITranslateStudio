using AITranslateStudio.Core.Translation;

namespace AITranslateStudio.App.ViewModels;

public sealed class TranslationPresetRowViewModel
{
    public TranslationPresetRowViewModel(TranslationPreset preset, string providerName, string promptName)
    {
        Preset = preset;
        Id = preset.Id;
        DisplayName = preset.Name;
        Provider = providerName;
        Prompt = promptName;
        Segment = $"{preset.SegmentTargetTokens}/{preset.SegmentMaximumTokens}";
    }

    public TranslationPreset Preset { get; }

    public Guid Id { get; }

    public string DisplayName { get; }

    public string Provider { get; }

    public string Prompt { get; }

    public string Segment { get; }
}
