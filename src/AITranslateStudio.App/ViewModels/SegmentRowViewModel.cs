using AITranslateStudio.Core.Segments;

namespace AITranslateStudio.App.ViewModels;

public sealed class SegmentRowViewModel
{
    public SegmentRowViewModel(SegmentMetadata metadata)
    {
        Index = (metadata.SegmentIndex + 1).ToString("000");
        TokenCount = metadata.TokenCount.ToString("N0");
        CharacterCount = metadata.CharacterCount.ToString("N0");
        PreviewText = metadata.PreviewText;
        Status = metadata.Status.ToString();
    }

    public string Index { get; }

    public string TokenCount { get; }

    public string CharacterCount { get; }

    public string PreviewText { get; }

    public string Status { get; }
}
