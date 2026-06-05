using AITranslateStudio.Core.Dictionaries;

namespace AITranslateStudio.Application.Translation;

public interface ITranslationOutputValidator
{
    TranslationOutputValidationResult Validate(DictionaryProtectionResult protection, string providerOutput);
}
