using AITranslateStudio.Core.Glossary;
using AITranslateStudio.Core.TextAnalysis;
using System.Text.Json;

namespace AITranslateStudio.Application.PreTranslation;

public sealed class GlossarySuggestionValidator : IGlossarySuggestionValidator
{
    public IReadOnlyList<GlossarySuggestion> ValidateJson(string projectId, string jobId, IReadOnlyList<PhraseCandidate> candidates, string json)
    {
        var candidateBySource = candidates.ToDictionary(candidate => candidate.SourceText, StringComparer.Ordinal);

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return CreateErrorSuggestions(projectId, jobId, candidates, "AI response must be a JSON array.");
            }

            var suggestions = new List<GlossarySuggestion>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                suggestions.Add(ValidateItem(projectId, jobId, candidateBySource, item));
            }

            return suggestions;
        }
        catch (JsonException ex)
        {
            return CreateErrorSuggestions(projectId, jobId, candidates, $"AI response JSON is invalid: {ex.Message}");
        }
    }

    private static GlossarySuggestion ValidateItem(string projectId, string jobId, IReadOnlyDictionary<string, PhraseCandidate> candidateBySource, JsonElement item)
    {
        var source = GetString(item, "source");
        var target = GetString(item, "target");
        var note = GetString(item, "note");
        var confidence = GetDouble(item, "confidence");
        var typeText = GetString(item, "type");
        var strategyText = GetString(item, "strategy");

        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(source) || !candidateBySource.TryGetValue(source, out var candidate))
        {
            errors.Add("source does not match an input candidate");
            candidate = new PhraseCandidate { SourceText = source };
        }

        if (!Enum.TryParse<GlossaryEntryType>(typeText, ignoreCase: false, out var type))
        {
            errors.Add("type is invalid");
            type = GlossaryEntryType.Unknown;
        }

        if (!Enum.TryParse<GlossaryStrategy>(strategyText, ignoreCase: false, out var strategy))
        {
            errors.Add("strategy is invalid");
            strategy = GlossaryStrategy.ReviewOnly;
        }

        if (confidence < 0 || confidence > 1)
        {
            errors.Add("confidence must be between 0 and 1");
            confidence = Math.Clamp(confidence, 0, 1);
        }

        if (string.IsNullOrWhiteSpace(target) && strategy is not GlossaryStrategy.Ignore and not GlossaryStrategy.ReviewOnly)
        {
            errors.Add("target must not be empty unless strategy is Ignore or ReviewOnly");
        }

        return new GlossarySuggestion
        {
            ProjectId = projectId,
            JobId = jobId,
            SourceText = candidate.SourceText,
            TargetText = target,
            Type = type,
            Strategy = strategy,
            Status = errors.Count == 0 ? GlossarySuggestionStatus.Suggested : GlossarySuggestionStatus.Error,
            Confidence = confidence,
            OccurrenceCount = candidate.OccurrenceCount,
            SampleContexts = candidate.SampleContexts,
            Note = errors.Count == 0 ? note : string.Join("; ", errors)
        };
    }

    private static IReadOnlyList<GlossarySuggestion> CreateErrorSuggestions(string projectId, string jobId, IReadOnlyList<PhraseCandidate> candidates, string error)
    {
        return candidates.Select(candidate => new GlossarySuggestion
        {
            ProjectId = projectId,
            JobId = jobId,
            SourceText = candidate.SourceText,
            Status = GlossarySuggestionStatus.Error,
            OccurrenceCount = candidate.OccurrenceCount,
            SampleContexts = candidate.SampleContexts,
            Note = error
        }).ToArray();
    }

    private static string GetString(JsonElement item, string propertyName)
    {
        return item.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString() ?? string.Empty
            : string.Empty;
    }

    private static double GetDouble(JsonElement item, string propertyName)
    {
        if (!item.TryGetProperty(propertyName, out var property))
        {
            return 0;
        }

        return property.ValueKind switch
        {
            JsonValueKind.Number when property.TryGetDouble(out var value) => value,
            JsonValueKind.String when double.TryParse(property.GetString(), out var value) => value,
            _ => 0
        };
    }
}
