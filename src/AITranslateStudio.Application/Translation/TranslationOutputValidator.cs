using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Core.Dictionaries;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Application.Translation;

public sealed partial class TranslationOutputValidator : ITranslationOutputValidator
{
    private readonly IDictionaryService _dictionaryService;

    public TranslationOutputValidator(IDictionaryService dictionaryService)
    {
        _dictionaryService = dictionaryService;
    }

    public TranslationOutputValidationResult Validate(DictionaryProtectionResult protection, string providerOutput)
    {
        var cleaned = RemoveAssistantPreamble(providerOutput).Trim();
        var issues = new List<string>();

        if (string.IsNullOrWhiteSpace(cleaned))
        {
            issues.Add("Provider returned empty output.");
        }

        if (AssistantPreambleRegex().IsMatch(cleaned))
        {
            issues.Add("Provider output contains assistant preamble.");
        }

        var tokenValidation = _dictionaryService.ValidateTokens(protection, cleaned);

        if (tokenValidation.MissingTokens.Count > 0)
        {
            issues.Add($"Missing protected token(s): {string.Join(", ", tokenValidation.MissingTokens)}.");
        }

        if (tokenValidation.DuplicatedTokens.Count > 0)
        {
            issues.Add($"Duplicated protected token(s): {string.Join(", ", tokenValidation.DuplicatedTokens)}.");
        }

        if (tokenValidation.UnexpectedTokens.Count > 0)
        {
            issues.Add($"Unexpected protected token(s): {string.Join(", ", tokenValidation.UnexpectedTokens)}.");
        }

        if (tokenValidation.BrokenTokens.Count > 0)
        {
            issues.Add($"Broken protected token(s): {string.Join(", ", tokenValidation.BrokenTokens)}.");
        }

        return new TranslationOutputValidationResult
        {
            CleanedText = cleaned,
            Issues = issues
        };
    }

    private static string RemoveAssistantPreamble(string text)
    {
        return PreambleRemovalRegex().Replace(text, string.Empty, 1);
    }

    [GeneratedRegex(@"^\s*(Here is|Here's|Sure,|Certainly,|Of course,|Bản dịch|Dưới đây là)[^\r\n]*[:：]\s*", RegexOptions.IgnoreCase)]
    private static partial Regex PreambleRemovalRegex();

    [GeneratedRegex(@"^\s*(Here is|Here's|Sure,|Certainly,|Of course,|Bản dịch|Dưới đây là)\b", RegexOptions.IgnoreCase)]
    private static partial Regex AssistantPreambleRegex();
}
