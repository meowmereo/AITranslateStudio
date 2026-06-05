using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Dictionaries;
using System.Text;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.Dictionaries;

public sealed partial class FileSystemDictionaryService : IDictionaryService
{
    private const string Header = "source\ttarget\ttype\tlockMode\tpriority\tenabled\tnote";

    private static readonly string[] DictionaryFiles =
    [
        "names.tsv",
        "terms.tsv",
        "titles.tsv",
        "places.tsv",
        "factions.tsv",
        "pronouns.tsv"
    ];

    private readonly string _globalDictionaryRoot;

    public FileSystemDictionaryService()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _globalDictionaryRoot = Path.Combine(appDataPath, "AITranslateStudio", "dictionaries");
    }

    public FileSystemDictionaryService(string globalDictionaryRoot)
    {
        _globalDictionaryRoot = globalDictionaryRoot;
    }

    public async Task<IReadOnlyList<DictionaryEntry>> LoadProjectEntriesAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default)
    {
        return await LoadEntriesFromRootAsync(ProjectDictionaryRoot(workspace), DictionaryScope.Project, cancellationToken).ConfigureAwait(false);
    }

    public async Task SaveProjectEntriesAsync(ProjectWorkspace workspace, IReadOnlyList<DictionaryEntry> entries, CancellationToken cancellationToken = default)
    {
        await SaveEntriesToRootAsync(ProjectDictionaryRoot(workspace), entries, DictionaryScope.Project, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DictionaryEntry>> LoadGlobalEntriesAsync(CancellationToken cancellationToken = default)
    {
        return await LoadEntriesFromRootAsync(_globalDictionaryRoot, DictionaryScope.Global, cancellationToken).ConfigureAwait(false);
    }

    public async Task SaveGlobalEntriesAsync(IReadOnlyList<DictionaryEntry> entries, CancellationToken cancellationToken = default)
    {
        await SaveEntriesToRootAsync(_globalDictionaryRoot, entries, DictionaryScope.Global, cancellationToken).ConfigureAwait(false);
    }

    public async Task ImportProjectEntriesAsync(ProjectWorkspace workspace, string sourceFilePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(sourceFilePath))
        {
            throw new FileNotFoundException("Dictionary import file was not found.", sourceFilePath);
        }

        var imported = await LoadEntriesFromFileAsync(sourceFilePath, DictionaryScope.Project, cancellationToken).ConfigureAwait(false);
        var existing = await LoadProjectEntriesAsync(workspace, cancellationToken).ConfigureAwait(false);
        var merged = existing.Concat(imported)
            .GroupBy(entry => NormalizeKey(entry.Source), StringComparer.Ordinal)
            .Select(group => group.Last())
            .ToArray();

        await SaveProjectEntriesAsync(workspace, merged, cancellationToken).ConfigureAwait(false);
    }

    public async Task ExportProjectEntriesAsync(ProjectWorkspace workspace, string targetFilePath, CancellationToken cancellationToken = default)
    {
        var entries = await LoadProjectEntriesAsync(workspace, cancellationToken).ConfigureAwait(false);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(targetFilePath))!);
        await WriteEntriesToFileAsync(targetFilePath, entries, cancellationToken).ConfigureAwait(false);
    }

    public async Task<DictionaryProtectionResult> ProtectAsync(ProjectWorkspace workspace, string text, CancellationToken cancellationToken = default)
    {
        var entries = await LoadMergedEntriesAsync(workspace, cancellationToken).ConfigureAwait(false);
        var matches = FindMatches(text, entries);
        var tokenCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        var tokenMap = new Dictionary<string, string>(StringComparer.Ordinal);
        var replacementByMatch = new Dictionary<DictionaryMatch, string>();
        var builder = new StringBuilder(text);

        foreach (var match in matches.Where(match => match.Entry.LockMode != DictionaryLockMode.HintOnly).OrderByDescending(match => match.StartIndex))
        {
            var replacement = match.Entry.LockMode == DictionaryLockMode.DirectReplace
                ? match.Entry.Target
                : CreateToken(match.Entry.Type, tokenCounts);

            if (match.Entry.LockMode == DictionaryLockMode.Token)
            {
                tokenMap[replacement] = match.Entry.Target;
            }

            replacementByMatch[match] = replacement;
            builder.Remove(match.StartIndex, match.Length);
            builder.Insert(match.StartIndex, replacement);
        }

        var protectedMatches = matches.Select(match =>
        {
            if (match.Entry.LockMode == DictionaryLockMode.HintOnly)
            {
                return match with { Replacement = match.Entry.Source };
            }

            var replacement = replacementByMatch[match];

            return match with
            {
                Token = match.Entry.LockMode == DictionaryLockMode.Token ? replacement : null,
                Replacement = replacement
            };
        }).ToArray();

        return new DictionaryProtectionResult
        {
            OriginalText = text,
            ProtectedText = builder.ToString(),
            Matches = protectedMatches,
            Hints = matches.Where(match => match.Entry.LockMode == DictionaryLockMode.HintOnly).Select(match => match.Entry).Distinct().ToArray(),
            TokenMap = tokenMap
        };
    }

    public string Restore(DictionaryProtectionResult protection, string translatedText)
    {
        var restored = translatedText;

        foreach (var token in protection.TokenMap.Keys.OrderByDescending(token => token.Length))
        {
            restored = restored.Replace(token, protection.TokenMap[token], StringComparison.Ordinal);
        }

        return restored;
    }

    public DictionaryValidationResult ValidateTokens(DictionaryProtectionResult protection, string translatedText)
    {
        var expectedTokens = protection.TokenMap.Keys.ToArray();
        var validTokens = ValidTokenRegex().Matches(translatedText).Select(match => match.Value).ToArray();
        var brokenTokens = TokenCandidateRegex().Matches(translatedText)
            .Select(match => match.Value)
            .Where(candidate => !ValidTokenRegex().IsMatch(candidate))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return new DictionaryValidationResult
        {
            MissingTokens = expectedTokens.Where(token => CountOccurrences(translatedText, token) == 0).ToArray(),
            DuplicatedTokens = expectedTokens.Where(token => CountOccurrences(translatedText, token) > 1).ToArray(),
            UnexpectedTokens = validTokens.Where(token => !protection.TokenMap.ContainsKey(token)).Distinct(StringComparer.Ordinal).ToArray(),
            BrokenTokens = brokenTokens
        };
    }

    private async Task<IReadOnlyList<DictionaryEntry>> LoadMergedEntriesAsync(ProjectWorkspace workspace, CancellationToken cancellationToken)
    {
        var global = await LoadGlobalEntriesAsync(cancellationToken).ConfigureAwait(false);
        var project = await LoadProjectEntriesAsync(workspace, cancellationToken).ConfigureAwait(false);

        return global.Concat(project)
            .Where(entry => entry.IsEnabled && !string.IsNullOrWhiteSpace(entry.Source))
            .GroupBy(entry => NormalizeKey(entry.Source), StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(entry => entry.Scope).ThenByDescending(entry => entry.Priority).First())
            .OrderByDescending(entry => entry.Source.Length)
            .ThenByDescending(entry => entry.Priority)
            .ThenByDescending(entry => entry.Scope)
            .ToArray();
    }

    private static IReadOnlyList<DictionaryMatch> FindMatches(string text, IReadOnlyList<DictionaryEntry> entries)
    {
        var occupied = new bool[text.Length];
        var matches = new List<DictionaryMatch>();

        foreach (var entry in entries)
        {
            var startIndex = 0;

            while (startIndex < text.Length)
            {
                var index = text.IndexOf(entry.Source, startIndex, StringComparison.Ordinal);
                if (index < 0)
                {
                    break;
                }

                if (!HasOverlap(occupied, index, entry.Source.Length))
                {
                    MarkOccupied(occupied, index, entry.Source.Length);
                    matches.Add(new DictionaryMatch
                    {
                        Entry = entry,
                        StartIndex = index,
                        Length = entry.Source.Length
                    });
                }

                startIndex = index + entry.Source.Length;
            }
        }

        return matches.OrderBy(match => match.StartIndex).ToArray();
    }

    private static async Task<IReadOnlyList<DictionaryEntry>> LoadEntriesFromRootAsync(string dictionaryRoot, DictionaryScope scope, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(dictionaryRoot);
        await EnsureDictionaryFilesAsync(dictionaryRoot, cancellationToken).ConfigureAwait(false);

        var entries = new List<DictionaryEntry>();
        foreach (var fileName in DictionaryFiles)
        {
            var path = Path.Combine(dictionaryRoot, fileName);
            entries.AddRange(await LoadEntriesFromFileAsync(path, scope, cancellationToken).ConfigureAwait(false));
        }

        return entries;
    }

    private static async Task SaveEntriesToRootAsync(string dictionaryRoot, IReadOnlyList<DictionaryEntry> entries, DictionaryScope scope, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(dictionaryRoot);
        await EnsureDictionaryFilesAsync(dictionaryRoot, cancellationToken).ConfigureAwait(false);

        foreach (var fileName in DictionaryFiles)
        {
            var type = TypeFromFileName(fileName);
            var fileEntries = entries.Select(entry => entry with { Scope = scope }).Where(entry => IsEntryForFile(entry, type)).ToArray();
            await WriteEntriesToFileAsync(Path.Combine(dictionaryRoot, fileName), fileEntries, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<IReadOnlyList<DictionaryEntry>> LoadEntriesFromFileAsync(string filePath, DictionaryScope scope, CancellationToken cancellationToken)
    {
        var lines = await File.ReadAllLinesAsync(filePath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        var entries = new List<DictionaryEntry>();

        foreach (var line in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
            {
                continue;
            }

            var columns = line.Split('\t');
            if (columns.Length < 2 || string.IsNullOrWhiteSpace(columns[0]))
            {
                continue;
            }

            entries.Add(new DictionaryEntry
            {
                Source = columns[0].Trim(),
                Target = columns.ElementAtOrDefault(1)?.Trim() ?? string.Empty,
                Type = ParseEnum(columns.ElementAtOrDefault(2), DictionaryEntryType.GeneralTerm),
                LockMode = ParseLockMode(columns.ElementAtOrDefault(3)),
                Priority = int.TryParse(columns.ElementAtOrDefault(4), out var priority) ? priority : 0,
                IsEnabled = !bool.TryParse(columns.ElementAtOrDefault(5), out var enabled) || enabled,
                Note = columns.ElementAtOrDefault(6)?.Trim() ?? string.Empty,
                Scope = scope
            });
        }

        return entries;
    }

    private static async Task WriteEntriesToFileAsync(string filePath, IReadOnlyList<DictionaryEntry> entries, CancellationToken cancellationToken)
    {
        var lines = entries
            .OrderBy(entry => entry.Type)
            .ThenBy(entry => entry.Source, StringComparer.Ordinal)
            .Select(entry => string.Join('\t',
                EscapeColumn(entry.Source),
                EscapeColumn(entry.Target),
                entry.Type,
                ToTsvLockMode(entry.LockMode),
                entry.Priority,
                entry.IsEnabled.ToString().ToLowerInvariant(),
                EscapeColumn(entry.Note)));

        await File.WriteAllLinesAsync(filePath, [Header, .. lines], new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }

    private static async Task EnsureDictionaryFilesAsync(string dictionaryRoot, CancellationToken cancellationToken)
    {
        foreach (var fileName in DictionaryFiles)
        {
            var path = Path.Combine(dictionaryRoot, fileName);
            if (!File.Exists(path))
            {
                await File.WriteAllTextAsync(path, Header + Environment.NewLine, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static string CreateToken(DictionaryEntryType type, Dictionary<string, int> tokenCounts)
    {
        var prefix = TokenPrefix(type);
        tokenCounts.TryGetValue(prefix, out var count);
        count++;
        tokenCounts[prefix] = count;
        return $"[{prefix}_{count:0000}]";
    }

    private static string TokenPrefix(DictionaryEntryType type)
    {
        return type switch
        {
            DictionaryEntryType.Character => "CHAR",
            DictionaryEntryType.Place => "PLACE",
            DictionaryEntryType.Faction => "FACTION",
            DictionaryEntryType.Skill => "SKILL",
            DictionaryEntryType.Cultivation => "CULT",
            DictionaryEntryType.Title => "TITLE",
            DictionaryEntryType.Pronoun => "PRON",
            DictionaryEntryType.ForbiddenTerm => "FORBID",
            DictionaryEntryType.DoNotTranslate => "KEEP",
            _ => "TERM"
        };
    }

    private static DictionaryEntryType TypeFromFileName(string fileName)
    {
        return fileName switch
        {
            "names.tsv" => DictionaryEntryType.Character,
            "titles.tsv" => DictionaryEntryType.Title,
            "places.tsv" => DictionaryEntryType.Place,
            "factions.tsv" => DictionaryEntryType.Faction,
            "pronouns.tsv" => DictionaryEntryType.Pronoun,
            _ => DictionaryEntryType.GeneralTerm
        };
    }

    private static bool IsEntryForFile(DictionaryEntry entry, DictionaryEntryType fileType)
    {
        return fileType == DictionaryEntryType.GeneralTerm
            ? entry.Type is DictionaryEntryType.GeneralTerm or DictionaryEntryType.Skill or DictionaryEntryType.Cultivation or DictionaryEntryType.ForbiddenTerm or DictionaryEntryType.DoNotTranslate
            : entry.Type == fileType;
    }

    private static DictionaryLockMode ParseLockMode(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "direct" or "directreplace" or "direct_replace" => DictionaryLockMode.DirectReplace,
            "hint" or "hintonly" or "hint_only" => DictionaryLockMode.HintOnly,
            _ => DictionaryLockMode.Token
        };
    }

    private static T ParseEnum<T>(string? value, T fallback)
        where T : struct
    {
        return Enum.TryParse<T>(value, true, out var parsed) ? parsed : fallback;
    }

    private static string ToTsvLockMode(DictionaryLockMode lockMode)
    {
        return lockMode switch
        {
            DictionaryLockMode.DirectReplace => "direct",
            DictionaryLockMode.HintOnly => "hint",
            _ => "token"
        };
    }

    private static string NormalizeKey(string value)
    {
        return value.Trim();
    }

    private static string EscapeColumn(string value)
    {
        return value.Replace('\t', ' ').Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim();
    }

    private static bool HasOverlap(bool[] occupied, int startIndex, int length)
    {
        return occupied.Skip(startIndex).Take(length).Any(value => value);
    }

    private static void MarkOccupied(bool[] occupied, int startIndex, int length)
    {
        for (var index = startIndex; index < startIndex + length; index++)
        {
            occupied[index] = true;
        }
    }

    private static int CountOccurrences(string text, string token)
    {
        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(token, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += token.Length;
        }

        return count;
    }

    private static string ProjectDictionaryRoot(ProjectWorkspace workspace)
    {
        return Path.Combine(workspace.RootPath, "dictionaries");
    }

    [GeneratedRegex(@"\[[A-Z]+_\d{4}\]")]
    private static partial Regex ValidTokenRegex();

    [GeneratedRegex(@"\[?[A-Z]+[-_]\d{1,4}\]?")]
    private static partial Regex TokenCandidateRegex();
}
