namespace AITranslateStudio.Core.Translation;

public sealed record ReviewSettings
{
    public bool CreateReviewDraft { get; init; } = true;
}
