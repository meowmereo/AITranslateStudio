using AITranslateStudio.Core.Glossary;

namespace AITranslateStudio.Application.PreTranslation;

public interface IGlossaryApplyService
{
    GlossaryApplyResult Apply(string sourceText, CustomGlossary? glossary, GlossaryApplyOptions options);

    string Restore(string translatedText, GlossaryApplyResult result, GlossaryApplyOptions options);
}
