namespace AITranslateStudio.Core.Glossary;

public enum GlossaryStrategy
{
    ProtectThenReplace,
    ReplaceBeforeTranslate,
    PromptOnly,
    TranslateOnly,
    Ignore,
    ReviewOnly
}
