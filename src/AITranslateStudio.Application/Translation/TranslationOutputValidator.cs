using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Core.Dictionaries;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Application.Translation;

public sealed partial class TranslationOutputValidator : ITranslationOutputValidator
{
    private const int MinimumSourceCjkForCompletenessCheck = 120;
    private const int MinimumResidualCjkForFailure = 24;
    private const double MaximumResidualCjkRatio = 0.05;
    private const double MinimumOutputToSourceCjkRatio = 0.35;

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

        AddCompletenessIssues(protection, cleaned, issues);

        return new TranslationOutputValidationResult
        {
            CleanedText = cleaned,
            Issues = issues
        };
    }

    private static void AddCompletenessIssues(DictionaryProtectionResult protection, string cleaned, List<string> issues)
    {
        var sourceCjkCount = CountCjkSourceCharacters(protection.OriginalText);
        if (sourceCjkCount < MinimumSourceCjkForCompletenessCheck || string.IsNullOrWhiteSpace(cleaned))
        {
            return;
        }

        var outputCjkCount = CountCjkSourceCharacters(RemoveProtectedTokens(cleaned));
        if (outputCjkCount >= MinimumResidualCjkForFailure
            && outputCjkCount > sourceCjkCount * MaximumResidualCjkRatio)
        {
            issues.Add($"Provider output still contains {outputCjkCount} Chinese source character(s), suggesting untranslated text remains.");
        }

        var outputLength = CountNonWhitespaceCharacters(cleaned);
        var minimumExpectedLength = (int)Math.Ceiling(sourceCjkCount * MinimumOutputToSourceCjkRatio);
        if (outputLength < minimumExpectedLength)
        {
            issues.Add($"Provider output is unexpectedly short ({outputLength} non-space character(s) for {sourceCjkCount} Chinese source character(s)).");
        }
    }

    private static string RemoveProtectedTokens(string text)
    {
        return ProtectedTokenRegex().Replace(text, string.Empty);
    }

    private static int CountNonWhitespaceCharacters(string text)
    {
        return text.Count(character => !char.IsWhiteSpace(character));
    }

    private static int CountCjkSourceCharacters(string text)
    {
        return text.Count(IsCjkSourceCharacter);
    }

    private static bool IsCjkSourceCharacter(char value)
    {
        return value is >= '\u3400' and <= '\u4DBF'
            or >= '\u4E00' and <= '\u9FFF'
            or >= '\uF900' and <= '\uFAFF';
    }

    private static string RemoveAssistantPreamble(string text)
    {
        return PreambleRemovalRegex().Replace(text, string.Empty, 1);
    }

    [GeneratedRegex(@"^\s*(Here is|Here's|Sure,|Certainly,|Of course,|Bản dịch|Dưới đây là)[^\r\n]*[:：]\s*", RegexOptions.IgnoreCase)]
    private static partial Regex PreambleRemovalRegex();

    [GeneratedRegex(@"^\s*(Here is|Here's|Sure,|Certainly,|Of course,|Bản dịch|Dưới đây là)\b", RegexOptions.IgnoreCase)]
    private static partial Regex AssistantPreambleRegex();

    [GeneratedRegex(@"\[[A-Z]+_\d{4}\]")]
    private static partial Regex ProtectedTokenRegex();
}
