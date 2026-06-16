using AITranslateStudio.Core.Glossary;
using System.Text;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Application.PreTranslation;

public sealed partial class GlossaryApplyService : IGlossaryApplyService
{
    public GlossaryApplyResult Apply(string sourceText, CustomGlossary? glossary, GlossaryApplyOptions options)
    {
        if (string.IsNullOrEmpty(sourceText) || glossary is null || glossary.Entries.Count == 0)
        {
            return new GlossaryApplyResult
            {
                OriginalText = sourceText,
                AppliedText = sourceText
            };
        }

        var occupied = new bool[sourceText.Length];
        var matches = new List<GlossaryApplyMatch>();
        var skipped = new List<GlossaryApplyMatch>();
        var restoreMap = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var entry in OrderEntries(glossary.Entries))
        {
            var replacementText = CreateReplacementText(entry, options, restoreMap);
            if (string.IsNullOrWhiteSpace(replacementText))
            {
                continue;
            }

            var startIndex = 0;
            while (startIndex < sourceText.Length)
            {
                var index = sourceText.IndexOf(entry.RawText, startIndex, StringComparison.Ordinal);
                if (index < 0)
                {
                    break;
                }

                var match = new GlossaryApplyMatch
                {
                    EntryId = entry.Id,
                    RawText = entry.RawText,
                    TargetText = string.IsNullOrWhiteSpace(entry.TargetText) ? entry.RawText : entry.TargetText,
                    Token = replacementText,
                    StartIndex = index,
                    Length = entry.RawText.Length,
                    Priority = entry.Priority
                };

                if (HasOverlap(occupied, index, entry.RawText.Length))
                {
                    skipped.Add(match);
                }
                else
                {
                    MarkOccupied(occupied, index, entry.RawText.Length);
                    matches.Add(match with { Replaced = true });
                    if (options.ReplaceRawWithTags)
                    {
                        restoreMap[replacementText] = match.TargetText;
                    }
                }

                startIndex = index + entry.RawText.Length;
            }
        }

        return new GlossaryApplyResult
        {
            OriginalText = sourceText,
            AppliedText = ReplaceMatches(sourceText, matches),
            Matches = matches.OrderBy(match => match.StartIndex).ToArray(),
            SkippedOverlaps = skipped.OrderBy(match => match.StartIndex).ToArray(),
            RestoreMap = restoreMap
        };
    }

    public string Restore(string translatedText, GlossaryApplyResult result, GlossaryApplyOptions options)
    {
        if (!options.ReplaceRawWithTags || !options.RestoreTagsAfterTranslation || result.RestoreMap.Count == 0)
        {
            return translatedText;
        }

        var restored = translatedText;
        foreach (var token in result.RestoreMap.Keys.OrderByDescending(token => token.Length))
        {
            restored = restored.Replace(token, result.RestoreMap[token], StringComparison.Ordinal);
        }

        return restored;
    }

    private static IEnumerable<CustomGlossaryEntry> OrderEntries(IEnumerable<CustomGlossaryEntry> entries)
    {
        return entries
            .Where(entry => entry.Enabled && !string.IsNullOrWhiteSpace(entry.RawText) && ShouldApply(entry.Strategy))
            .OrderByDescending(entry => entry.RawText.Length)
            .ThenByDescending(entry => entry.Priority)
            .ThenBy(entry => entry.RawText, StringComparer.Ordinal);
    }

    private static bool ShouldApply(GlossaryStrategy strategy)
    {
        return strategy is GlossaryStrategy.ProtectThenReplace or GlossaryStrategy.ReplaceBeforeTranslate;
    }

    private static string CreateReplacementText(CustomGlossaryEntry entry, GlossaryApplyOptions options, IReadOnlyDictionary<string, string> restoreMap)
    {
        if (!options.ReplaceRawWithTags)
        {
            return entry.TargetText;
        }

        var normalizedTag = NormalizePlaceholderTag(entry.Tag);
        var baseToken = $"<{normalizedTag}>";
        var targetText = string.IsNullOrWhiteSpace(entry.TargetText) ? entry.RawText : entry.TargetText;
        if (!restoreMap.TryGetValue(baseToken, out var existingTarget) || string.Equals(existingTarget, targetText, StringComparison.Ordinal))
        {
            return baseToken;
        }

        var suffix = 2;
        while (restoreMap.ContainsKey($"<{normalizedTag}_{suffix}>"))
        {
            suffix++;
        }

        return $"<{normalizedTag}_{suffix}>";
    }

    private static string ReplaceMatches(string sourceText, IReadOnlyList<GlossaryApplyMatch> matches)
    {
        if (matches.Count == 0)
        {
            return sourceText;
        }

        var builder = new StringBuilder(sourceText);
        foreach (var match in matches.OrderByDescending(match => match.StartIndex))
        {
            builder.Remove(match.StartIndex, match.Length);
            builder.Insert(match.StartIndex, match.Token);
        }

        return builder.ToString();
    }

    private static bool HasOverlap(bool[] occupied, int startIndex, int length)
    {
        for (var offset = 0; offset < length; offset++)
        {
            if (occupied[startIndex + offset])
            {
                return true;
            }
        }

        return false;
    }

    private static void MarkOccupied(bool[] occupied, int startIndex, int length)
    {
        for (var offset = 0; offset < length; offset++)
        {
            occupied[startIndex + offset] = true;
        }
    }

    private static string NormalizePlaceholderTag(string tag)
    {
        var normalized = PlaceholderTagRegex().Replace(tag.Trim(), string.Empty);
        return string.IsNullOrWhiteSpace(normalized) ? "term" : normalized;
    }

    [GeneratedRegex(@"[^A-Za-z0-9_-]")]
    private static partial Regex PlaceholderTagRegex();
}
