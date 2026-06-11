using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Providers;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Diagnostics;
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
        httpRequest.Headers.Add("x-goog-api-key", apiKey);

        var stopwatch = Stopwatch.StartNew();
        using var response = await client.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        stopwatch.Stop();

        if (!response.IsSuccessStatusCode)
        {
            throw new ProviderRequestException(ClassifyFailure(response.StatusCode, responseText), $"Gemini request failed with {(int)response.StatusCode}: {TrimForError(responseText)}");
        }

        var json = JObject.Parse(responseText);
        var translated = string.Concat(json["candidates"]?.FirstOrDefault()?["content"]?["parts"]?
            .Select(part => part?["text"]?.Value<string>())
            .Where(text => !string.IsNullOrWhiteSpace(text)) ?? []);

        if (string.IsNullOrWhiteSpace(translated))
        {
            var finishReason = json["candidates"]?.FirstOrDefault()?["finishReason"]?.Value<string>();
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(finishReason)
                ? "Gemini response did not contain translated text."
                : $"Gemini response did not contain translated text. FinishReason={finishReason}");
        }

        return new TranslationProviderResponse
        {
            TranslatedText = translated.Trim(),
            InputTokens = json["usageMetadata"]?["promptTokenCount"]?.Value<int>() ?? EstimateTokens(request.Prompt + request.SourceText),
            OutputTokens = json["usageMetadata"]?["candidatesTokenCount"]?.Value<int>() ?? EstimateTokens(translated),
            Duration = stopwatch.Elapsed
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
                ? ProviderFailureKind.QuotaExceeded
                : ProviderFailureKind.RateLimit;
        }

        if (text.Contains("quota", StringComparison.Ordinal))
        {
            return ProviderFailureKind.QuotaExceeded;
        }

        return ProviderFailureKind.Unknown;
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
