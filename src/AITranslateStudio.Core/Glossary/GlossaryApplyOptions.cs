namespace AITranslateStudio.Core.Glossary;

public sealed record GlossaryApplyOptions
{
    public bool ReplaceRawWithTags { get; init; } = true;

    public bool RestoreTagsAfterTranslation { get; init; } = true;
}
