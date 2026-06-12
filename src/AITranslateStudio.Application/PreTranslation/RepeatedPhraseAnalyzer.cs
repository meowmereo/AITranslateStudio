using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.TextAnalysis;
using System.Text;

namespace AITranslateStudio.Application.PreTranslation;

public sealed class RepeatedPhraseAnalyzer : IRepeatedPhraseAnalyzer
{
    public async Task<IReadOnlyList<PhraseCandidate>> AnalyzeAsync(ProjectWorkspace workspace, GlossaryBuildJobConfig config, CancellationToken cancellationToken = default)
    {
        var normalizedConfig = NormalizeConfig(config, workspace);
        var text = await LoadSourceTextAsync(workspace, normalizedConfig, cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var run in ExtractCjkRuns(text))
        {
            for (var length = normalizedConfig.MinPhraseLength; length <= normalizedConfig.MaxPhraseLength; length++)
            {
                if (run.Length < length)
                {
                    continue;
                }

                for (var index = 0; index <= run.Length - length; index++)
                {
                    var phrase = run.Substring(index, length);
                    if (IsNoisyPhrase(phrase))
                    {
                        continue;
                    }

                    counts[phrase] = counts.TryGetValue(phrase, out var count) ? count + 1 : 1;
                }
            }
        }

        return counts
            .Where(pair => pair.Value >= normalizedConfig.MinOccurrences)
            .Select(pair => CreateCandidate(workspace, text, pair.Key, pair.Value, normalizedConfig))
            .OrderByDescending(candidate => candidate.Score)
            .ThenByDescending(candidate => candidate.PhraseLength)
            .ThenBy(candidate => candidate.SourceText, StringComparer.Ordinal)
            .Take(normalizedConfig.MaxCandidates)
            .ToArray();
    }

    private static GlossaryBuildJobConfig NormalizeConfig(GlossaryBuildJobConfig config, ProjectWorkspace workspace)
    {
        var minLength = Math.Max(1, config.MinPhraseLength);
        var maxLength = Math.Max(minLength, config.MaxPhraseLength);

        return config with
        {
            ProjectId = string.IsNullOrWhiteSpace(config.ProjectId) ? workspace.Metadata.Id.ToString("N") : config.ProjectId,
            MinPhraseLength = minLength,
            MaxPhraseLength = maxLength,
            MinOccurrences = Math.Max(1, config.MinOccurrences),
            MaxCandidates = Math.Max(1, config.MaxCandidates),
            SampleContextsPerTerm = Math.Max(1, config.SampleContextsPerTerm),
            MaxContextCharsPerSample = Math.Max(20, config.MaxContextCharsPerSample)
        };
    }

    private static async Task<string> LoadSourceTextAsync(ProjectWorkspace workspace, GlossaryBuildJobConfig config, CancellationToken cancellationToken)
    {
        var chapterPaths = ResolveChapterPaths(workspace, config);
        var builder = new StringBuilder();

        foreach (var chapterPath in chapterPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            builder.AppendLine(await File.ReadAllTextAsync(chapterPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false));
        }

        return builder.ToString();
    }

    private static IReadOnlyList<string> ResolveChapterPaths(ProjectWorkspace workspace, GlossaryBuildJobConfig config)
    {
        var chaptersRoot = Path.GetFullPath(Path.Combine(workspace.RootPath, "source", "chapters"));
        var paths = config.ChapterSourceFilePaths.Count == 0
            ? Directory.Exists(chaptersRoot) ? Directory.EnumerateFiles(chaptersRoot, "*.txt") : []
            : config.ChapterSourceFilePaths;

        return paths
            .Select(Path.GetFullPath)
            .Where(path => path.StartsWith(chaptersRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(path))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static PhraseCandidate CreateCandidate(ProjectWorkspace workspace, string text, string phrase, int count, GlossaryBuildJobConfig config)
    {
        return new PhraseCandidate
        {
            ProjectId = config.ProjectId,
            SourceText = phrase,
            OccurrenceCount = count,
            PhraseLength = phrase.Length,
            Score = count * Math.Log(phrase.Length + 1),
            SampleContexts = CreateSampleContexts(text, phrase, config),
            Status = "Candidate"
        };
    }

    private static IReadOnlyList<string> CreateSampleContexts(string text, string phrase, GlossaryBuildJobConfig config)
    {
        var contexts = new List<string>();
        var startIndex = 0;
        var sideLength = Math.Max(1, config.MaxContextCharsPerSample / 2);

        while (contexts.Count < config.SampleContextsPerTerm && startIndex < text.Length)
        {
            var index = text.IndexOf(phrase, startIndex, StringComparison.Ordinal);
            if (index < 0)
            {
                break;
            }

            var start = Math.Max(0, index - sideLength);
            var end = Math.Min(text.Length, index + phrase.Length + sideLength);
            var sample = text[start..end].Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim();
            if (!contexts.Contains(sample, StringComparer.Ordinal))
            {
                contexts.Add(sample);
            }

            startIndex = index + phrase.Length;
        }

        return contexts;
    }

    private static IReadOnlyList<string> ExtractCjkRuns(string text)
    {
        var runs = new List<string>();
        var builder = new StringBuilder();

        foreach (var character in text)
        {
            if (IsCjk(character))
            {
                builder.Append(character);
                continue;
            }

            FlushRun(builder, runs);
        }

        FlushRun(builder, runs);
        return runs;
    }

    private static void FlushRun(StringBuilder builder, List<string> runs)
    {
        if (builder.Length > 0)
        {
            runs.Add(builder.ToString());
            builder.Clear();
        }
    }

    private static bool IsCjk(char character)
    {
        return character >= 0x4E00 && character <= 0x9FFF;
    }

    private static bool IsNoisyPhrase(string phrase)
    {
        return phrase.Distinct().Count() == 1;
    }
}
