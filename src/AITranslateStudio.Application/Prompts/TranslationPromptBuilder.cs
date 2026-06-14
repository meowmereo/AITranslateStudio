using AITranslateStudio.Core.Dictionaries;
using System.Text;

namespace AITranslateStudio.Application.Prompts;

public sealed class TranslationPromptBuilder : ITranslationPromptBuilder
{
    public string LockedCorePrompt { get; } = string.Join(Environment.NewLine,
    [
        "Translate the source text only.",
        "Return only translated content.",
        "Do not explain, summarize, add notes, introductions, or conclusions.",
        "Preserve paragraph breaks, line breaks, punctuation, and protected tokens exactly.",
        "Do not modify text inside protected tokens such as [CHAR_0001]."
    ]);

    public TranslationPrompt Build(TranslationPromptRequest request)
    {
        var stylePrompt = string.IsNullOrWhiteSpace(request.StylePrompt)
            ? "Use natural Vietnamese prose."
            : request.StylePrompt.Trim();
        var glossary = BuildGlossary(request.GlossaryEntries);
        var instructionPrompt = new StringBuilder()
            .AppendLine("# Core")
            .AppendLine(LockedCorePrompt)
            .AppendLine()
            .AppendLine("# Translation Profile")
            .AppendLine($"Source language: {Fallback(request.SourceLanguage, "auto")}")
            .AppendLine($"Target language: {Fallback(request.TargetLanguage, "vi-VN")}")
            .AppendLine($"Genre: {Fallback(request.Genre, "General")}")
            .AppendLine()
            .AppendLine("# Style")
            .AppendLine(stylePrompt)
            .AppendLine()
            .AppendLine("# Terminology Rules")
            .AppendLine(Fallback(request.TerminologyRules, "(none)"))
            .AppendLine()
            .AppendLine("# Output Rules")
            .AppendLine(Fallback(request.OutputRules, "Return only translated content."))
            .AppendLine()
            .AppendLine("# Glossary")
            .AppendLine(string.IsNullOrWhiteSpace(glossary) ? "(none)" : glossary)
            .ToString();
        var fullPrompt = new StringBuilder(instructionPrompt)
            .AppendLine()
            .AppendLine("# Source")
            .Append(request.ProtectedSourceText)
            .ToString();

        return new TranslationPrompt
        {
            CorePrompt = LockedCorePrompt,
            StylePrompt = stylePrompt,
            DynamicGlossary = glossary,
            SourceText = request.ProtectedSourceText,
            InstructionPrompt = instructionPrompt,
            FullPrompt = fullPrompt
        };
    }

    private static string Fallback(string value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    private static string BuildGlossary(IReadOnlyList<DictionaryEntry> entries)
    {
        var lines = entries
            .Where(entry => entry.IsEnabled && !string.IsNullOrWhiteSpace(entry.Source) && !string.IsNullOrWhiteSpace(entry.Target))
            .GroupBy(entry => entry.Source.Trim(), StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(entry => entry.Scope).ThenByDescending(entry => entry.Priority).First())
            .OrderBy(entry => entry.Source, StringComparer.Ordinal)
            .Select(entry => $"{entry.Source.Trim()}={entry.Target.Trim()}");

        return string.Join(Environment.NewLine, lines);
    }
}
