using AITranslateStudio.Application;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Providers;
using AITranslateStudio.Providers.Baidu;
using AITranslateStudio.Providers.Gemini;
using AITranslateStudio.Providers.OpenAI;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Web;

namespace AITranslateStudio.Tests.Providers;

public sealed class ProviderSystemTests
{
    [Fact]
    public void ProviderRegistry_Should_ListRegisteredProviders()
    {
        var services = new ServiceCollection()
            .AddApplicationServices()
            .AddProviderServices();

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IProviderRegistry>();

        registry.GetProviders().Should().Contain(descriptor => descriptor.ProviderId == "openai" && descriptor.Category == ProviderCategory.Ai && !descriptor.IsSimulation);
        registry.GetProviders().Should().Contain(descriptor => descriptor.ProviderId == "gemini" && descriptor.Category == ProviderCategory.Ai && !descriptor.IsSimulation);
        registry.GetProviders().Should().Contain(descriptor => descriptor.ProviderId == "baidu" && descriptor.Category == ProviderCategory.MachineTranslation && !descriptor.IsSimulation);
        registry.GetProviders().Should().NotContain(descriptor => descriptor.ProviderId == "mock.ai");
    }

    [Fact]
    public void ProviderRegistry_Should_ThrowForUnknownProvider()
    {
        var services = new ServiceCollection()
            .AddApplicationServices()
            .AddProviderServices();

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IProviderRegistry>();

        var act = () => registry.GetProvider("missing.provider");
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ProviderResolver_Should_ReturnClearErrorForUnknownProviderId()
    {
        var resolver = new ProviderResolver(new ProviderRegistry([]));

        var act = () => resolver.Resolve(new ProviderProfile { Name = "Broken", ProviderId = "missing.provider" });

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Broken*missing.provider*");
    }

    [Fact]
    public void ProviderResolver_Should_AcceptLegacyOpenAiCompatProviderId()
    {
        var services = new ServiceCollection()
            .AddApplicationServices()
            .AddProviderServices();

        using var provider = services.BuildServiceProvider();
        var resolver = provider.GetRequiredService<IProviderResolver>();

        resolver.Resolve(new ProviderProfile { Name = "Legacy", ProviderId = "openai.compat" })
            .Descriptor.ProviderId.Should().Be("openai");
    }

    [Fact]
    public void ProviderKeySelector_Should_SelectFirstEnabledKeyByPriorityAndSkipFailedKeys()
    {
        var firstKey = new ProviderKey { DisplayName = "First", Priority = 1 };
        var secondKey = new ProviderKey { DisplayName = "Second", Priority = 2 };
        var disabledKey = new ProviderKey { DisplayName = "Disabled", Priority = 0, IsEnabled = false };
        var profile = new ProviderProfile
        {
            KeyPool = [secondKey, disabledKey, firstKey]
        };
        var selector = new ProviderKeySelector();

        selector.SelectKey(profile).Should().Be(firstKey);
        selector.SelectKey(profile, new HashSet<Guid> { firstKey.Id }).Should().Be(secondKey);
    }

    [Fact]
    public void ProviderKeySelector_Should_SkipCooldownKeys()
    {
        var now = DateTimeOffset.UtcNow;
        var cooldownKey = new ProviderKey { DisplayName = "Cooling", Priority = 1, CooldownUntilUtc = now.AddMinutes(1) };
        var availableKey = new ProviderKey { DisplayName = "Available", Priority = 2 };
        var selector = new ProviderKeySelector();

        selector.SelectKey(new ProviderProfile { KeyPool = [cooldownKey, availableKey] }, nowUtc: now).Should().Be(availableKey);
    }

    [Fact]
    public async Task OpenAiCompatibleProvider_Should_PostChatCompletionAndParseResponse()
    {
        var handler = new CapturingHandler("""{"model":"gpt-test","choices":[{"finish_reason":"stop","message":{"content":"Xin chào"}}],"usage":{"prompt_tokens":10,"completion_tokens":3,"total_tokens":13}}""");
        var provider = new OpenAiCompatibleTranslationProvider(new FakeHttpClientFactory(new HttpClient(handler)), new ServiceCollection().BuildServiceProvider());

        var response = await provider.TranslateAsync(new TranslationProviderRequest
        {
            SourceText = "hello",
            Prompt = "Translate.",
            Profile = new ProviderProfile
            {
                ProviderId = OpenAiCompatibleTranslationProvider.Id,
                ModelId = "real-model",
                SettingsJson = """{"baseUrl":"https://example.test/v1"}"""
            },
            KeyReference = new ProviderKey { EncryptedSecretReference = "test-key" }
        });

        response.TranslatedText.Should().Be("Xin chào");
        response.InputTokens.Should().Be(10);
        response.OutputTokens.Should().Be(3);
        response.Warnings.Should().Contain("Model=gpt-test");
        response.Warnings.Should().Contain("FinishReason=stop");
        response.Warnings.Should().Contain("TotalTokens=13");
        handler.RequestUri!.ToString().Should().Be("https://example.test/v1/chat/completions");
        handler.Authorization.Should().Be("Bearer test-key");
        handler.RequestBody.Should().Contain("\"model\":\"real-model\"");
        handler.RequestBody.Should().Contain("\"content\":\"Translate.\"");
    }

    [Fact]
    public async Task OpenAiCompatibleProvider_Should_RunLocalProfileWithoutApiKey()
    {
        var handler = new CapturingHandler("""{"choices":[{"message":{"content":"Xin chào local"}}]}""");
        var services = new ServiceCollection()
            .AddSingleton<IProviderSecretProtector, ThrowOnEmptySecretProtector>()
            .BuildServiceProvider();
        var provider = new OpenAiCompatibleTranslationProvider(new FakeHttpClientFactory(new HttpClient(handler)), services);

        var response = await provider.TranslateAsync(new TranslationProviderRequest
        {
            SourceText = "hello",
            Prompt = "Translate.",
            Profile = new ProviderProfile
            {
                ProviderId = OpenAiCompatibleTranslationProvider.Id,
                ModelId = "local-model",
                SettingsJson = """{"baseUrl":"http://localhost:11434/v1","apiKeyRequired":false}"""
            }
        });

        response.TranslatedText.Should().Be("Xin chào local");
        handler.RequestUri!.ToString().Should().Be("http://localhost:11434/v1/chat/completions");
        handler.Authorization.Should().BeEmpty();
    }

    [Fact]
    public async Task GeminiProvider_Should_PostGenerateContentAndParseResponse()
    {
        var handler = new CapturingHandler("""
        {
          "candidates": [
            {
              "finishReason": "STOP",
              "content": {
                "parts": [
                  { "text": "Xin chào" }
                ]
              },
              "safetyRatings": [
                { "category": "HARM_CATEGORY_DANGEROUS_CONTENT", "probability": "LOW" }
              ]
            }
          ],
          "usageMetadata": {
            "promptTokenCount": 11,
            "candidatesTokenCount": 4,
            "totalTokenCount": 15
          }
        }
        """);
        var provider = new GeminiTranslationProvider(new FakeHttpClientFactory(new HttpClient(handler)), new ServiceCollection().BuildServiceProvider());

        var response = await provider.TranslateAsync(new TranslationProviderRequest
        {
            SourceText = "hello",
            Prompt = "Translate.",
            Profile = new ProviderProfile
            {
                ProviderId = GeminiTranslationProvider.Id,
                ModelId = "gemini-custom",
                SettingsJson = """{"baseUrl":"https://generativelanguage.googleapis.com/v1beta"}"""
            },
            KeyReference = new ProviderKey { EncryptedSecretReference = "test-key" },
            MaxOutputTokens = 1200
        });

        response.TranslatedText.Should().Be("Xin chào");
        response.InputTokens.Should().Be(11);
        response.OutputTokens.Should().Be(4);
        response.Warnings.Should().Contain("FinishReason=STOP");
        response.Warnings.Should().Contain("TotalTokens=15");
        response.Warnings.Should().Contain(warning => warning.Contains("HARM_CATEGORY_DANGEROUS_CONTENT=LOW", StringComparison.Ordinal));
        handler.RequestUri!.ToString().Should().Be("https://generativelanguage.googleapis.com/v1beta/models/gemini-custom:generateContent");
        handler.GoogleApiKey.Should().Be("test-key");
        handler.RequestBody.Should().Contain("\"systemInstruction\"");
        handler.RequestBody.Should().Contain("\"maxOutputTokens\":1200");
    }

    [Fact]
    public async Task GeminiProvider_Should_ReportSafetyBlockDetailsWhenResponseHasNoText()
    {
        var handler = new CapturingHandler("""
        {
          "promptFeedback": {
            "blockReason": "SAFETY",
            "safetyRatings": [
              { "category": "HARM_CATEGORY_SEXUALLY_EXPLICIT", "probability": "HIGH" }
            ]
          },
          "candidates": [
            {
              "finishReason": "SAFETY",
              "safetyRatings": [
                { "category": "HARM_CATEGORY_SEXUALLY_EXPLICIT", "probability": "HIGH" }
              ]
            }
          ]
        }
        """);
        var provider = new GeminiTranslationProvider(new FakeHttpClientFactory(new HttpClient(handler)), new ServiceCollection().BuildServiceProvider());

        var translate = async () => await provider.TranslateAsync(new TranslationProviderRequest
        {
            SourceText = "blocked source",
            Prompt = "Translate.",
            Profile = new ProviderProfile
            {
                ProviderId = GeminiTranslationProvider.Id,
                ModelId = "gemini-custom",
                SettingsJson = """{"baseUrl":"https://generativelanguage.googleapis.com/v1beta"}"""
            },
            KeyReference = new ProviderKey { EncryptedSecretReference = "test-key" }
        });

        await translate.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*FinishReason=SAFETY*BlockReason=SAFETY*HARM_CATEGORY_SEXUALLY_EXPLICIT=HIGH*");
    }

    [Fact]
    public async Task BaiduTranslateProvider_Should_PostSignedFormAndParseResponse()
    {
        var handler = new CapturingHandler("""
        {
          "from": "zh",
          "to": "vie",
          "trans_result": [
            { "src": "你好", "dst": "Xin chào" }
          ]
        }
        """);
        var provider = new BaiduTranslateProvider(new FakeHttpClientFactory(new HttpClient(handler)), new ServiceCollection().BuildServiceProvider());

        var response = await provider.TranslateAsync(new TranslationProviderRequest
        {
            SourceText = "你好",
            Profile = new ProviderProfile
            {
                ProviderId = BaiduTranslateProvider.Id,
                ModelId = "general",
                SettingsJson = """{"baseUrl":"https://fanyi-api.baidu.com"}"""
            },
            KeyReference = new ProviderKey { EncryptedSecretReference = "test-app:test-key" },
            Metadata = new Dictionary<string, string>
            {
                ["sourceLanguage"] = "zh-CN",
                ["targetLanguage"] = "vi-VN"
            }
        });

        var form = HttpUtility.ParseQueryString(handler.RequestBody);

        response.TranslatedText.Should().Be("Xin chào");
        handler.RequestUri!.ToString().Should().Be("https://fanyi-api.baidu.com/api/trans/vip/translate");
        form["appid"].Should().Be("test-app");
        form["q"].Should().Be("你好");
        form["from"].Should().Be("zh");
        form["to"].Should().Be("vie");
        form["salt"].Should().NotBeNullOrWhiteSpace();
        form["sign"].Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task BaiduTranslateProvider_Should_AcceptConfigBlockKeyFormat()
    {
        var handler = new CapturingHandler("""
        {
          "from": "zh",
          "to": "vie",
          "trans_result": [
            { "src": "你好", "dst": "Xin chào" }
          ]
        }
        """);
        var provider = new BaiduTranslateProvider(new FakeHttpClientFactory(new HttpClient(handler)), new ServiceCollection().BuildServiceProvider());

        _ = await provider.TranslateAsync(new TranslationProviderRequest
        {
            SourceText = "你好",
            Profile = new ProviderProfile
            {
                ProviderId = BaiduTranslateProvider.Id,
                ModelId = "general",
                SettingsJson = """{"baseUrl":"https://fanyi-api.baidu.com"}"""
            },
            KeyReference = new ProviderKey
            {
                EncryptedSecretReference = """
                <!-- Baidu Translate Api
                APP ID：test-app
                KEY：test-key -->
                """
            }
        });

        var form = HttpUtility.ParseQueryString(handler.RequestBody);

        form["appid"].Should().Be("test-app");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{"error":{"message":"bad key"}}""", ProviderFailureKind.Authentication)]
    [InlineData((HttpStatusCode)429, """{"error":{"message":"insufficient_quota"}}""", ProviderFailureKind.QuotaExceeded)]
    [InlineData((HttpStatusCode)429, """{"error":{"message":"rate limit"}}""", ProviderFailureKind.RateLimit)]
    public async Task OpenAiCompatibleProvider_Should_ClassifyRetryableKeyFailures(HttpStatusCode statusCode, string body, ProviderFailureKind expectedKind)
    {
        var provider = new OpenAiCompatibleTranslationProvider(new FakeHttpClientFactory(new HttpClient(new CapturingHandler(body, statusCode))), new ServiceCollection().BuildServiceProvider());

        var act = () => provider.TranslateAsync(new TranslationProviderRequest
        {
            SourceText = "hello",
            Profile = new ProviderProfile
            {
                ProviderId = OpenAiCompatibleTranslationProvider.Id,
                ModelId = "custom-model",
                SettingsJson = """{"baseUrl":"https://example.test/v1"}"""
            },
            KeyReference = new ProviderKey { EncryptedSecretReference = "test-key" }
        });

        var exception = await act.Should().ThrowAsync<ProviderRequestException>();
        exception.Which.FailureKind.Should().Be(expectedKind);
        exception.Which.ShouldTryNextKey.Should().BeTrue();
    }

    private sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpClient _client;

        public FakeHttpClientFactory(HttpClient client)
        {
            _client = client;
        }

        public HttpClient CreateClient(string name)
        {
            return _client;
        }
    }

    private sealed class ThrowOnEmptySecretProtector : IProviderSecretProtector
    {
        public string Protect(string secret)
        {
            return secret;
        }

        public string Unprotect(string protectedSecret)
        {
            if (string.IsNullOrWhiteSpace(protectedSecret))
            {
                throw new ArgumentException("Protected secret cannot be empty.", nameof(protectedSecret));
            }

            return protectedSecret;
        }
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        private readonly string _response;

        private readonly HttpStatusCode _statusCode;

        public CapturingHandler(string response, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            _response = response;
            _statusCode = statusCode;
        }

        public Uri? RequestUri { get; private set; }

        public string RequestBody { get; private set; } = string.Empty;

        public string Authorization { get; private set; } = string.Empty;

        public string GoogleApiKey { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            Authorization = request.Headers.Authorization?.ToString() ?? string.Empty;
            GoogleApiKey = request.Headers.TryGetValues("x-goog-api-key", out var values) ? values.FirstOrDefault() ?? string.Empty : string.Empty;
            RequestBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_response)
            };
        }
    }
}
