using AITranslateStudio.Application.Translation;
using AITranslateStudio.Core.Dictionaries;
using AITranslateStudio.Infrastructure.Dictionaries;
using FluentAssertions;

namespace AITranslateStudio.Tests.Translation;

public sealed class TranslationOutputValidatorTests
{
    [Fact]
    public void Validate_Should_RemoveAssistantPreambleAndAcceptValidTokens()
    {
        var validator = new TranslationOutputValidator(new FileSystemDictionaryService(CreateRoot()));
        var protection = new DictionaryProtectionResult
        {
            TokenMap = new Dictionary<string, string> { ["[CHAR_0001]"] = "Tiêu Viêm" }
        };

        var result = validator.Validate(protection, "Here is the translation: [CHAR_0001] đi tới.");

        result.IsValid.Should().BeTrue();
        result.CleanedText.Should().Be("[CHAR_0001] đi tới.");
    }

    [Fact]
    public void Validate_Should_ReportEmptyAndTokenIssues()
    {
        var validator = new TranslationOutputValidator(new FileSystemDictionaryService(CreateRoot()));
        var protection = new DictionaryProtectionResult
        {
            TokenMap = new Dictionary<string, string> { ["[CHAR_0001]"] = "Tiêu Viêm" }
        };

        var result = validator.Validate(protection, "[CHAR_0001] [CHAR_0001] [PLACE_0001] [CHAR-0001");

        result.IsValid.Should().BeFalse();
        result.Issues.Should().Contain(issue => issue.Contains("Duplicated", StringComparison.Ordinal));
        result.Issues.Should().Contain(issue => issue.Contains("Unexpected", StringComparison.Ordinal));
        result.Issues.Should().Contain(issue => issue.Contains("Broken", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_Should_ReportResidualChineseForLongChineseSource()
    {
        var validator = new TranslationOutputValidator(new FileSystemDictionaryService(CreateRoot()));
        var source = string.Concat(Enumerable.Repeat("凌峰看着师娘走进大厅，众人屏息凝神。", 20));
        var protection = new DictionaryProtectionResult
        {
            OriginalText = source,
            ProtectedText = source
        };

        var result = validator.Validate(protection, string.Concat(Enumerable.Repeat("凌峰看着师娘。", 8)));

        result.IsValid.Should().BeFalse();
        result.Issues.Should().Contain(issue => issue.Contains("Chinese source character", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_Should_ReportUnexpectedlyShortOutputForLongChineseSource()
    {
        var validator = new TranslationOutputValidator(new FileSystemDictionaryService(CreateRoot()));
        var source = string.Concat(Enumerable.Repeat("凌峰看着师娘走进大厅，众人屏息凝神。", 20));
        var protection = new DictionaryProtectionResult
        {
            OriginalText = source,
            ProtectedText = source
        };

        var result = validator.Validate(protection, "Bản dịch bị cụt.");

        result.IsValid.Should().BeFalse();
        result.Issues.Should().Contain(issue => issue.Contains("unexpectedly short", StringComparison.Ordinal));
    }

    private static string CreateRoot()
    {
        return Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "global-dictionaries");
    }
}
