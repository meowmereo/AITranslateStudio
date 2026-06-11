using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Providers;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AITranslateStudio.Providers.Baidu;

public sealed class BaiduTranslateProvider : IMachineTranslationProvider
{
    public const string Id = "baidu";

    private const string DefaultBaseUrl = "https://fanyi-api.baidu.com";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IServiceProvider _serviceProvider;

    public BaiduTranslateProvider(IHttpClientFactory httpClientFactory, IServiceProvider serviceProvider)
    {
        _httpClientFactory = httpClientFactory;
        _serviceProvider = serviceProvider;
    }

    public ProviderDescriptor Descriptor { get; } = new(
        Id,
        "Baidu Translate",
        ProviderCategory.MachineTranslation,
        ProviderCapability.Translation | ProviderCapability.ConnectionTest);

    public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = ResolveCredentials(request.KeyReference);
        return Task.FromResult(new ProviderConnectionResult(true, "Baidu Translate profile is configured."));
    }

    public async Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        var (appId, secretKey) = ResolveCredentials(request.KeyReference);
        var sourceText = request.SourceText;
        if (string.IsNullOrWhiteSpace(sourceText))
        {
            throw new InvalidOperationException("Baidu Translate source text is empty.");
        }

        var salt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
        var sign = ComputeMd5(appId + sourceText + salt + secretKey);
        var form = new Dictionary<string, string>
        {
            ["q"] = sourceText,
            ["from"] = MapLanguage(GetMetadata(request, "sourceLanguage", "auto")),
            ["to"] = MapLanguage(GetMetadata(request, "targetLanguage", "vi-VN")),
            ["appid"] = appId,
            ["salt"] = salt,
            ["sign"] = sign
        };

        var client = _httpClientFactory.CreateClient(nameof(BaiduTranslateProvider));
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildEndpoint(request.Profile))
        {
            Content = new FormUrlEncodedContent(form)
        };

        var stopwatch = Stopwatch.StartNew();
        using var response = await client.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        stopwatch.Stop();

        if (!response.IsSuccessStatusCode)
        {
            throw new ProviderRequestException(ClassifyFailure(response.StatusCode, responseText), $"Baidu Translate request failed with {(int)response.StatusCode}: {TrimForError(responseText)}");
        }

        var json = JObject.Parse(responseText);
        var errorCode = json["error_code"]?.Value<string>();
        if (!string.IsNullOrWhiteSpace(errorCode))
        {
            throw new ProviderRequestException(ClassifyFailure(errorCode), $"Baidu Translate error {errorCode}: {json["error_msg"]?.Value<string>() ?? TrimForError(responseText)}");
        }

        var translated = string.Join(Environment.NewLine, json["trans_result"]?
            .Select(item => item?["dst"]?.Value<string>())
            .Where(text => !string.IsNullOrWhiteSpace(text)) ?? []);

        if (string.IsNullOrWhiteSpace(translated))
        {
            throw new InvalidOperationException("Baidu Translate response did not contain translated text.");
        }

        return new TranslationProviderResponse
        {
            TranslatedText = translated.Trim(),
            InputTokens = EstimateTokens(sourceText),
            OutputTokens = EstimateTokens(translated),
            Duration = stopwatch.Elapsed
        };
    }

    private (string AppId, string SecretKey) ResolveCredentials(ProviderKey? keyReference)
    {
        if (keyReference is null || string.IsNullOrWhiteSpace(keyReference.EncryptedSecretReference))
        {
            throw new InvalidOperationException("Baidu Translate needs a protected key in APPID:KEY format.");
        }

        var protector = _serviceProvider.GetService<IProviderSecretProtector>();
        var secret = protector is null
            ? keyReference.EncryptedSecretReference
            : protector.Unprotect(keyReference.EncryptedSecretReference);
        var credentials = ParseCredentials(secret);
        if (credentials is null)
        {
            throw new InvalidOperationException("Baidu Translate key must be entered as APPID:KEY or a Baidu config block with APP ID and KEY.");
        }

        return credentials.Value;
    }

    private static (string AppId, string SecretKey)? ParseCredentials(string secret)
    {
        var parts = secret.Split(':', 2, StringSplitOptions.TrimEntries);
        if (parts.Length == 2 && !string.IsNullOrWhiteSpace(parts[0]) && !string.IsNullOrWhiteSpace(parts[1]))
        {
            return (parts[0].Trim(), parts[1].Trim());
        }

        var appId = ExtractConfigValue(secret, "APP ID");
        var key = ExtractConfigValue(secret, "KEY");
        return string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(key)
            ? null
            : (appId, key);
    }

    private static string ExtractConfigValue(string text, string label)
    {
        foreach (var line in text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n'))
        {
            var trimmed = line.Trim().TrimStart('<', '!', '-', ' ').TrimEnd('-', '>', ' ');
            var separatorIndex = trimmed.IndexOf('：');
            if (separatorIndex < 0)
            {
                separatorIndex = trimmed.IndexOf(':');
            }

            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = trimmed[..separatorIndex].Trim();
            if (!string.Equals(key, label, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return trimmed[(separatorIndex + 1)..].Trim();
        }

        return string.Empty;
    }

    private static Uri BuildEndpoint(ProviderProfile profile)
    {
        var baseUrl = ParseBaseUrl(profile.SettingsJson).TrimEnd('/');
        return baseUrl.EndsWith("/api/trans/vip/translate", StringComparison.OrdinalIgnoreCase)
            ? new Uri(baseUrl)
            : new Uri(baseUrl + "/api/trans/vip/translate");
    }

    private static string ParseBaseUrl(string settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return DefaultBaseUrl;
        }

        try
        {
            var json = JObject.Parse(settingsJson);
            var baseUrl = json["baseUrl"]?.Value<string>();
            return string.IsNullOrWhiteSpace(baseUrl) ? DefaultBaseUrl : baseUrl.Trim();
        }
        catch
        {
            return DefaultBaseUrl;
        }
    }

    private static string GetMetadata(TranslationProviderRequest request, string key, string fallback)
    {
        return request.Metadata.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : fallback;
    }

    private static string MapLanguage(string language)
    {
        return language.Trim().ToLowerInvariant() switch
        {
            "" => "auto",
            "auto" => "auto",
            "zh" or "zh-cn" or "zh-hans" or "cn" => "zh",
            "zh-tw" or "zh-hant" or "cht" => "cht",
            "vi" or "vi-vn" or "vie" => "vie",
            "ja" or "ja-jp" or "jp" => "jp",
            "ko" or "ko-kr" or "kor" => "kor",
            "en" or "en-us" or "en-gb" => "en",
            "fr" or "fr-fr" => "fra",
            "es" or "es-es" => "spa",
            "de" or "de-de" => "de",
            "ru" or "ru-ru" => "ru",
            "th" or "th-th" => "th",
            "pt" or "pt-br" or "pt-pt" => "pt",
            _ => language.Trim()
        };
    }

    private static string ComputeMd5(string value)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static ProviderFailureKind ClassifyFailure(System.Net.HttpStatusCode statusCode, string responseText)
    {
        if (statusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            return ProviderFailureKind.Authentication;
        }

        return (int)statusCode == 429 || responseText.Contains("rate", StringComparison.OrdinalIgnoreCase)
            ? ProviderFailureKind.RateLimit
            : ProviderFailureKind.Unknown;
    }

    private static ProviderFailureKind ClassifyFailure(string errorCode)
    {
        return errorCode switch
        {
            "52003" or "54001" => ProviderFailureKind.Authentication,
            "54003" => ProviderFailureKind.RateLimit,
            "54004" => ProviderFailureKind.QuotaExceeded,
            _ => ProviderFailureKind.Unknown
        };
    }

    private static string TrimForError(string value)
    {
        return value.Length <= 500 ? value : value[..500];
    }

    private static int EstimateTokens(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? 0 : Math.Max(1, text.Length / 4);
    }
}
