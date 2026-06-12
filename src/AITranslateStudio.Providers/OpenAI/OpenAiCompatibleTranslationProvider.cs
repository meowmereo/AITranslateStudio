using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Providers;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;

namespace AITranslateStudio.Providers.OpenAI;

public sealed class OpenAiCompatibleTranslationProvider : IAiTranslationProvider
{
    public const string Id = "openai";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IServiceProvider _serviceProvider;

    public OpenAiCompatibleTranslationProvider(IHttpClientFactory httpClientFactory, IServiceProvider serviceProvider)
    {
        _httpClientFactory = httpClientFactory;
        _serviceProvider = serviceProvider;
    }

    public ProviderDescriptor Descriptor { get; } = new(
        Id,
        "OpenAI Compatible",
        ProviderCategory.Ai,
        ProviderCapability.Translation | ProviderCapability.ConnectionTest);

    public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settings = OpenAiCompatibleSettings.Parse(request.Profile.SettingsJson);
        ValidateRequest(request, settings);
        return Task.FromResult(new ProviderConnectionResult(true, "OpenAI-compatible profile is configured."));
    }

    public async Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
    {
        var settings = OpenAiCompatibleSettings.Parse(request.Profile.SettingsJson);
        ValidateRequest(request, settings);
        var apiKey = ResolveApiKey(request.KeyReference);
        var client = _httpClientFactory.CreateClient(nameof(OpenAiCompatibleTranslationProvider));
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildEndpoint(settings))
        {
            Content = new StringContent(BuildPayload(request, settings), Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        var stopwatch = Stopwatch.StartNew();
        using var response = await client.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        stopwatch.Stop();

        if (!response.IsSuccessStatusCode)
        {
            throw new ProviderRequestException(ClassifyFailure(response.StatusCode, responseText), $"Provider request failed with {(int)response.StatusCode}: {TrimForError(responseText)}");
        }

        var json = JObject.Parse(responseText);
        var translated = json["choices"]?.FirstOrDefault()?["message"]?["content"]?.Value<string>()
            ?? json["choices"]?.FirstOrDefault()?["text"]?.Value<string>()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(translated))
        {
            throw new InvalidOperationException("Provider response did not contain translated text.");
        }

        return new TranslationProviderResponse
        {
            TranslatedText = translated.Trim(),
            InputTokens = json["usage"]?["prompt_tokens"]?.Value<int>() ?? EstimateTokens(request.Prompt + request.SourceText),
            OutputTokens = json["usage"]?["completion_tokens"]?.Value<int>() ?? EstimateTokens(translated),
            Duration = stopwatch.Elapsed
        };
    }

    private static void ValidateRequest(TranslationProviderRequest request, OpenAiCompatibleSettings settings)
    {
        if (string.IsNullOrWhiteSpace(request.Profile.ModelId))
        {
            throw new InvalidOperationException("Provider profile model ID is required.");
        }

        if (settings.ApiKeyRequired && (request.KeyReference is null || string.IsNullOrWhiteSpace(request.KeyReference.EncryptedSecretReference)))
        {
            throw new InvalidOperationException("Provider profile needs a protected API key.");
        }
    }

    private string ResolveApiKey(ProviderKey? keyReference)
    {
        var protectedSecret = keyReference?.EncryptedSecretReference ?? string.Empty;
        if (string.IsNullOrWhiteSpace(protectedSecret))
        {
            return string.Empty;
        }

        var protector = _serviceProvider.GetService<IProviderSecretProtector>();
        return protector is null ? protectedSecret : protector.Unprotect(protectedSecret);
    }

    private static Uri BuildEndpoint(OpenAiCompatibleSettings settings)
    {
        var baseUrl = settings.BaseUrl.TrimEnd('/');
        var path = settings.ChatCompletionsPath.StartsWith('/')
            ? settings.ChatCompletionsPath
            : "/" + settings.ChatCompletionsPath;
        return new Uri(baseUrl + path);
    }

    private static string BuildPayload(TranslationProviderRequest request, OpenAiCompatibleSettings settings)
    {
        var payload = new JObject
        {
            ["model"] = request.Profile.ModelId,
            ["messages"] = new JArray
            {
                new JObject
                {
                    ["role"] = "system",
                    ["content"] = string.IsNullOrWhiteSpace(request.Prompt)
                        ? "Translate the user content. Return only translated content."
                        : request.Prompt
                },
                new JObject
                {
                    ["role"] = "user",
                    ["content"] = request.SourceText
                }
            }
        };

        var temperature = request.Temperature ?? settings.Temperature;
        if (temperature is not null)
        {
            payload["temperature"] = temperature.Value;
        }

        var maxOutputTokens = request.MaxOutputTokens ?? request.Profile.MaxOutputTokens;
        if (maxOutputTokens is > 0)
        {
            payload["max_tokens"] = maxOutputTokens.Value;
        }

        return payload.ToString(Formatting.None);
    }

    private static string TrimForError(string value)
    {
        return value.Length <= 500 ? value : value[..500];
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
            return text.Contains("quota", StringComparison.Ordinal) || text.Contains("insufficient_quota", StringComparison.Ordinal)
                ? ProviderFailureKind.QuotaExceeded
                : ProviderFailureKind.RateLimit;
        }

        if (text.Contains("quota", StringComparison.Ordinal))
        {
            return ProviderFailureKind.QuotaExceeded;
        }

        return ProviderFailureKind.Unknown;
    }

    private static int EstimateTokens(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? 0 : Math.Max(1, text.Length / 4);
    }
}
