using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Providers;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;

namespace AITranslateStudio.Providers.Gemini;

public sealed class GeminiTranslationProvider : IAiTranslationProvider
{
    public const string Id = "gemini";

    private const string DefaultBaseUrl = "https://generativelanguage.googleapis.com/v1beta";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IServiceProvider _serviceProvider;

    public GeminiTranslationProvider(IHttpClientFactory httpClientFactory, IServiceProvider serviceProvider)
    {
        _httpClientFactory = httpClientFactory;
        _serviceProvider = serviceProvider;
    }

    public ProviderDescriptor Descriptor { get; } = new(
        Id,
        "Gemini",
        ProviderCategory.Ai,
        ProviderCapability.Translation | ProviderCapability.ConnectionTest | ProviderCapability.JsonOutput | ProviderCapability.LargeContext);

    public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateRequest(request);
        return Task.FromResult(new ProviderConnectionResult(true, "Gemini profile is configured."));
    }

    public async Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);
        var apiKey = ResolveApiKey(request.KeyReference);
        var client = _httpClientFactory.CreateClient(nameof(GeminiTranslationProvider));
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildEndpoint(request.Profile))
        {
            Content = new StringContent(BuildPayload(request), Encoding.UTF8, "application/json")
        };
        httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpRequest.Headers.Add("x-goog-api-key", apiKey);

        var stopwatch = Stopwatch.StartNew();
        using var response = await client.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        stopwatch.Stop();

        if (!response.IsSuccessStatusCode)
        {
            throw new ProviderRequestException(ClassifyFailure(response.StatusCode, responseText), $"Gemini request failed with {(int)response.StatusCode}: {ExtractErrorMessage(responseText)}");
        }

        var json = JObject.Parse(responseText);
        var candidate = json["candidates"]?.FirstOrDefault();
        var translated = string.Concat(candidate?["content"]?["parts"]?
            .Select(part => part?["text"]?.Value<string>())
            .Where(text => !string.IsNullOrWhiteSpace(text)) ?? []);

        if (string.IsNullOrWhiteSpace(translated))
        {
            throw new InvalidOperationException(CreateEmptyResponseError(json));
        }

        return new TranslationProviderResponse
        {
            TranslatedText = translated.Trim(),
            InputTokens = json["usageMetadata"]?["promptTokenCount"]?.Value<int>() ?? EstimateTokens(request.Prompt + request.SourceText),
            OutputTokens = json["usageMetadata"]?["candidatesTokenCount"]?.Value<int>() ?? EstimateTokens(translated),
            Duration = stopwatch.Elapsed,
            Warnings = BuildWarnings(json, candidate)
        };
    }

    private static void ValidateRequest(TranslationProviderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Profile.ModelId))
        {
            throw new InvalidOperationException("Gemini profile model ID is required.");
        }

        if (request.KeyReference is null || string.IsNullOrWhiteSpace(request.KeyReference.EncryptedSecretReference))
        {
            throw new InvalidOperationException("Gemini profile needs a protected API key.");
        }
    }

    private string ResolveApiKey(ProviderKey? keyReference)
    {
        var protectedSecret = keyReference?.EncryptedSecretReference ?? string.Empty;
        var protector = _serviceProvider.GetService<IProviderSecretProtector>();
        return protector is null ? protectedSecret : protector.Unprotect(protectedSecret);
    }

    private static Uri BuildEndpoint(ProviderProfile profile)
    {
        var baseUrl = ParseBaseUrl(profile.SettingsJson).TrimEnd('/');
        var modelPath = profile.ModelId.Trim().StartsWith("models/", StringComparison.OrdinalIgnoreCase)
            ? profile.ModelId.Trim()
            : "models/" + profile.ModelId.Trim();

        return new Uri($"{baseUrl}/{modelPath}:generateContent");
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
        catch (JsonException)
        {
            return DefaultBaseUrl;
        }
    }

    private static string BuildPayload(TranslationProviderRequest request)
    {
        var payload = new JObject
        {
            ["contents"] = new JArray
            {
                new JObject
                {
                    ["role"] = "user",
                    ["parts"] = new JArray
                    {
                        new JObject
                        {
                            ["text"] = request.SourceText
                        }
                    }
                }
            }
        };

        if (!string.IsNullOrWhiteSpace(request.Prompt))
        {
            payload["systemInstruction"] = new JObject
            {
                ["parts"] = new JArray
                {
                    new JObject
                    {
                        ["text"] = request.Prompt
                    }
                }
            };
        }

        var generationConfig = new JObject();
        var temperature = request.Temperature ?? request.Profile.Temperature;
        if (temperature is not null)
        {
            generationConfig["temperature"] = temperature.Value;
        }

        var maxOutputTokens = request.MaxOutputTokens ?? request.Profile.MaxOutputTokens;
        if (maxOutputTokens is > 0)
        {
            generationConfig["maxOutputTokens"] = maxOutputTokens.Value;
        }

        if (generationConfig.HasValues)
        {
            payload["generationConfig"] = generationConfig;
        }

        return payload.ToString(Formatting.None);
    }

    private static string CreateEmptyResponseError(JObject json)
    {
        var details = new List<string>();
        var finishReason = json["candidates"]?.FirstOrDefault()?["finishReason"]?.Value<string>();
        var blockReason = json["promptFeedback"]?["blockReason"]?.Value<string>();
        var safetyRatings = ReadSafetyRatings(json);

        if (!string.IsNullOrWhiteSpace(finishReason))
        {
            details.Add($"FinishReason={finishReason}");
        }

        if (!string.IsNullOrWhiteSpace(blockReason))
        {
            details.Add($"BlockReason={blockReason}");
        }

        if (safetyRatings.Count > 0)
        {
            details.Add($"Safety={string.Join(", ", safetyRatings)}");
        }

        return details.Count == 0
            ? "Gemini response did not contain translated text."
            : $"Gemini response did not contain translated text. {string.Join("; ", details)}";
    }

    private static IReadOnlyList<string> ReadSafetyRatings(JObject json)
    {
        var ratings = new List<string>();
        var candidateRatings = json["candidates"]?.FirstOrDefault()?["safetyRatings"]?.Children() ?? Enumerable.Empty<JToken>();
        foreach (var rating in candidateRatings)
        {
            var category = rating?["category"]?.Value<string>();
            var probability = rating?["probability"]?.Value<string>();
            if (!string.IsNullOrWhiteSpace(category) || !string.IsNullOrWhiteSpace(probability))
            {
                ratings.Add($"{category ?? "Unknown"}={probability ?? "Unknown"}");
            }
        }

        var promptRatings = json["promptFeedback"]?["safetyRatings"]?.Children() ?? Enumerable.Empty<JToken>();
        foreach (var rating in promptRatings)
        {
            var category = rating?["category"]?.Value<string>();
            var probability = rating?["probability"]?.Value<string>();
            if (!string.IsNullOrWhiteSpace(category) || !string.IsNullOrWhiteSpace(probability))
            {
                ratings.Add($"{category ?? "Unknown"}={probability ?? "Unknown"}");
            }
        }

        return ratings.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static ProviderFailureKind ClassifyFailure(System.Net.HttpStatusCode statusCode, string responseText)
    {
        var text = responseText.ToLowerInvariant();

        if (statusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            return ProviderFailureKind.Authentication;
        }

        if ((int)statusCode == 429)
        {
            return text.Contains("quota", StringComparison.Ordinal)
                || text.Contains("resource_exhausted", StringComparison.Ordinal)
                || text.Contains("billing", StringComparison.Ordinal)
                ? ProviderFailureKind.QuotaExceeded
                : ProviderFailureKind.RateLimit;
        }

        if (text.Contains("quota", StringComparison.Ordinal)
            || text.Contains("resource_exhausted", StringComparison.Ordinal)
            || text.Contains("billing", StringComparison.Ordinal))
        {
            return ProviderFailureKind.QuotaExceeded;
        }

        if (text.Contains("rate", StringComparison.Ordinal)
            || text.Contains("too many requests", StringComparison.Ordinal))
        {
            return ProviderFailureKind.RateLimit;
        }

        return ProviderFailureKind.Unknown;
    }

    private static string ExtractErrorMessage(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "empty provider error response";
        }

        try
        {
            var json = JObject.Parse(value);
            var message = json["error"]?["message"]?.Value<string>()
                ?? json["message"]?.Value<string>()
                ?? json["error"]?.Value<string>();
            var status = json["error"]?["status"]?.Value<string>();
            if (!string.IsNullOrWhiteSpace(message))
            {
                return string.IsNullOrWhiteSpace(status)
                    ? TrimForError(message)
                    : $"{status}: {TrimForError(message)}";
            }
        }
        catch (JsonException)
        {
        }

        return TrimForError(value);
    }

    private static string TrimForError(string value)
    {
        var normalized = value.Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();
        return normalized.Length <= 500 ? normalized : normalized[..500];
    }

    private static IReadOnlyList<string> BuildWarnings(JObject json, JToken? candidate)
    {
        var warnings = new List<string>();
        var finishReason = candidate?["finishReason"]?.Value<string>();
        var blockReason = json["promptFeedback"]?["blockReason"]?.Value<string>();
        var totalTokens = json["usageMetadata"]?["totalTokenCount"]?.Value<int>();
        var safetyRatings = ReadSafetyRatings(json);

        if (!string.IsNullOrWhiteSpace(finishReason))
        {
            warnings.Add($"FinishReason={finishReason}");
        }

        if (!string.IsNullOrWhiteSpace(blockReason))
        {
            warnings.Add($"BlockReason={blockReason}");
        }

        if (totalTokens is not null)
        {
            warnings.Add($"TotalTokens={totalTokens.Value}");
        }

        if (safetyRatings.Count > 0)
        {
            warnings.Add($"Safety={string.Join(", ", safetyRatings)}");
        }

        return warnings;
    }

    private static int EstimateTokens(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? 0 : Math.Max(1, text.Length / 4);
    }
}
