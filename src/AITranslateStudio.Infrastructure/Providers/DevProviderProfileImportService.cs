using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core.Providers;
using System.Text.RegularExpressions;

namespace AITranslateStudio.Infrastructure.Providers;

public sealed partial class DevProviderProfileImportService : IProviderProfileImportService
{
    private readonly IAppSettingsService _settingsService;
    private readonly IProviderSecretProtector _secretProtector;

    public DevProviderProfileImportService(IAppSettingsService settingsService, IProviderSecretProtector secretProtector)
    {
        _settingsService = settingsService;
        _secretProtector = secretProtector;
    }

    public async Task<ProviderProfileImportResult> ImportDevProfilesAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            throw new FileNotFoundException("Provider profile config was not found.", filePath);
        }

        var text = await File.ReadAllTextAsync(filePath, cancellationToken).ConfigureAwait(false);
        var importedProfiles = ParseProfiles(text).ToList();
        var settings = await _settingsService.LoadAsync(cancellationToken).ConfigureAwait(false);
        var existingProfiles = settings.ProviderProfiles.ToList();
        var importedKeyCount = 0;

        foreach (var profile in importedProfiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var existingProfile = existingProfiles.FirstOrDefault(existing => string.Equals(existing.Name, profile.Name, StringComparison.OrdinalIgnoreCase));
            var keyReferences = profile.Keys
                .Select((key, index) => new ProviderKeyReference
                {
                    DisplayName = $"{profile.Name} Key {index + 1}",
                    EncryptedSecretReference = _secretProtector.Protect(key),
                    Priority = index + 1
                })
                .ToList();

            importedKeyCount += keyReferences.Count;

            var providerProfile = (existingProfile ?? new ProviderProfile
            {
                Name = profile.Name,
                ProviderId = profile.ProviderId,
                Category = profile.Category,
                Priority = existingProfiles.Count + 1
            }) with
            {
                ProviderId = profile.ProviderId,
                Category = profile.Category,
                KeyPool = keyReferences,
                SettingsJson = profile.SettingsJson
            };

            existingProfiles.RemoveAll(existing => existing.Id == providerProfile.Id);
            existingProfiles.Add(providerProfile);
        }

        await _settingsService.SaveAsync(settings with
        {
            ProviderProfiles = existingProfiles
                .OrderBy(profile => profile.Priority)
                .ThenBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
                .ToList()
        }, cancellationToken).ConfigureAwait(false);

        return new ProviderProfileImportResult(importedProfiles.Count, importedKeyCount);
    }

    private static IEnumerable<ParsedProviderProfile> ParseProfiles(string text)
    {
        foreach (Match match in ProfileLineRegex().Matches(text))
        {
            var name = match.Groups["name"].Value.Trim();
            var rawValues = match.Groups["values"].Value;
            var keys = rawValues
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .ToList();

            yield return new ParsedProviderProfile(
                name,
                NormalizeProviderId(name),
                ResolveCategory(name),
                keys,
                "{}");
        }

        var baiduMatch = BaiduCommentRegex().Match(text);

        if (baiduMatch.Success)
        {
            var appId = baiduMatch.Groups["appId"].Value.Trim();
            var secret = baiduMatch.Groups["secret"].Value.Trim();

            if (!string.IsNullOrWhiteSpace(appId) && !string.IsNullOrWhiteSpace(secret))
            {
                yield return new ParsedProviderProfile(
                    "baidu",
                    "baidu",
                    ProviderCategory.MachineTranslation,
                    [$"{appId}:{secret}"],
                    "{}");
            }
        }
    }

    private static string NormalizeProviderId(string name)
    {
        return name.StartsWith("gemini", StringComparison.OrdinalIgnoreCase)
            ? "gemini"
            : name.ToLowerInvariant();
    }

    private static ProviderCategory ResolveCategory(string providerId)
    {
        return providerId.StartsWith("deepl", StringComparison.OrdinalIgnoreCase)
            || providerId.StartsWith("baidu", StringComparison.OrdinalIgnoreCase)
            ? ProviderCategory.MachineTranslation
            : ProviderCategory.Ai;
    }

    [GeneratedRegex("\"(?<name>[^\"]+)\"\\s*:\\s*\\[(?<values>[^\\]]*)\\]", RegexOptions.Multiline)]
    private static partial Regex ProfileLineRegex();

    [GeneratedRegex("APP ID：(?<appId>[^\\r\\n]+)[\\s\\S]*?密钥：(?<secret>[^\\r\\n<]+)", RegexOptions.Multiline)]
    private static partial Regex BaiduCommentRegex();

    private sealed record ParsedProviderProfile(
        string Name,
        string ProviderId,
        ProviderCategory Category,
        IReadOnlyList<string> Keys,
        string SettingsJson);
}
