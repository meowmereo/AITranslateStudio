using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Prompts;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Application.Translation;
using AITranslateStudio.Core.Dictionaries;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Infrastructure.Dictionaries;
using AITranslateStudio.Infrastructure.Translation;
using FluentAssertions;

namespace AITranslateStudio.Tests.Translation;

public sealed class ProviderTranslationPipelineTests
{
    [Fact]
    public async Task TranslateSegmentAsync_Should_ProtectBuildPromptValidateRetryAndRestore()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = new ProjectWorkspace(root, new ProjectMetadata { Title = "Pipeline Test" });
            IDictionaryService dictionaryService = new FileSystemDictionaryService(Path.Combine(root, "global-dictionaries"));
            await dictionaryService.SaveProjectEntriesAsync(workspace,
            [
                new DictionaryEntry { Source = "萧炎", Target = "Tiêu Viêm", Type = DictionaryEntryType.Character, LockMode = DictionaryLockMode.Token },
                new DictionaryEntry { Source = "云岚宗", Target = "Vân Lam Tông", Type = DictionaryEntryType.Faction, LockMode = DictionaryLockMode.HintOnly }
            ]);

            var provider = new RetryThenValidProvider();
            var profile = new ProviderProfile
            {
                ProviderId = RetryThenValidProvider.Id,
                ModelId = "test-model",
                KeyPool = [new ProviderKey { DisplayName = "Primary", Priority = 1, EncryptedSecretReference = "key" }]
            };
            var pipeline = new ProviderTranslationPipeline(
                dictionaryService,
                new TranslationPromptBuilder(),
                new TranslationOutputValidator(dictionaryService),
                new ProviderResolver(new ProviderRegistry([provider])),
                new ProviderKeySelector(),
                new InMemoryProviderProfileService(profile),
                new InMemorySettingsService { Settings = new AppSettings { TranslationStylePrompt = "Use wuxia terminology." } });

            var result = await pipeline.TranslateSegmentAsync(new TranslationPipelineRequest
            {
                Workspace = workspace,
                SourceText = "萧炎望着云岚宗。",
                ProviderProfile = profile
            });

            result.TranslatedText.Should().Be("Tiêu Viêm nhìn Vân Lam Tông.");
            result.Attempts.Should().Be(2);
            result.ProtectedSourceText.Should().Contain("[CHAR_0001]");
            result.Prompt.FullPrompt.Should().Contain("Use wuxia terminology.");
            result.Prompt.DynamicGlossary.Should().Contain("萧炎=Tiêu Viêm");
            result.Prompt.DynamicGlossary.Should().Contain("云岚宗=Vân Lam Tông");
            provider.LastRequestPrompt.Should().Contain("# Core");
            provider.LastRequestPrompt.Should().NotContain("# Source");
            provider.LastRequestPrompt.Should().NotContain("[CHAR_0001]望着云岚宗。");
            provider.LastRequestSource.Should().Contain("[CHAR_0001]");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task TranslateSegmentAsync_Should_CooldownFailedKeyAndTryNextKey()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = new ProjectWorkspace(root, new ProjectMetadata { Title = "Pipeline Test" });
            IDictionaryService dictionaryService = new FileSystemDictionaryService(Path.Combine(root, "global-dictionaries"));
            var firstKey = new ProviderKey { DisplayName = "First", Priority = 1, EncryptedSecretReference = "first" };
            var secondKey = new ProviderKey { DisplayName = "Second", Priority = 2, EncryptedSecretReference = "second" };
            var profile = new ProviderProfile
            {
                ProviderId = RateLimitThenValidProvider.Id,
                ModelId = "free-form-model",
                KeyPool = [firstKey, secondKey]
            };
            var profileService = new InMemoryProviderProfileService(profile);
            var provider = new RateLimitThenValidProvider(firstKey.Id);
            var pipeline = new ProviderTranslationPipeline(
                dictionaryService,
                new TranslationPromptBuilder(),
                new TranslationOutputValidator(dictionaryService),
                new ProviderResolver(new ProviderRegistry([provider])),
                new ProviderKeySelector(),
                profileService,
                new InMemorySettingsService());

            var result = await pipeline.TranslateSegmentAsync(new TranslationPipelineRequest
            {
                Workspace = workspace,
                SourceText = "Plain text.",
                ProviderProfile = profile
            });

            result.TranslatedText.Should().Be("Plain text.");
            profileService.Profile.KeyPool[0].CooldownUntilUtc.Should().NotBeNull();
            profileService.Profile.KeyPool[0].LastError.Should().Contain("rate limited");
            profileService.Profile.KeyPool[1].LastUsedAtUtc.Should().NotBeNull();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task TranslateSegmentAsync_Should_RespectProviderAttemptLimit()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = new ProjectWorkspace(root, new ProjectMetadata { Title = "Pipeline Attempt Test" });
            IDictionaryService dictionaryService = new FileSystemDictionaryService(Path.Combine(root, "global-dictionaries"));
            var provider = new EmptyThenValidProvider();
            var profile = new ProviderProfile
            {
                ProviderId = EmptyThenValidProvider.Id,
                ModelId = "test-model",
                KeyPool = [new ProviderKey { DisplayName = "Primary", Priority = 1, EncryptedSecretReference = "key" }]
            };
            var pipeline = new ProviderTranslationPipeline(
                dictionaryService,
                new TranslationPromptBuilder(),
                new TranslationOutputValidator(dictionaryService),
                new ProviderResolver(new ProviderRegistry([provider])),
                new ProviderKeySelector(),
                new InMemoryProviderProfileService(profile),
                new InMemorySettingsService());

            var act = () => pipeline.TranslateSegmentAsync(new TranslationPipelineRequest
            {
                Workspace = workspace,
                SourceText = "萧炎望着云岚宗。",
                ProviderProfile = profile,
                ProviderAttemptLimit = 1
            });

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*after 1 attempt*");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task TranslateSegmentAsync_Should_RetryWhenProviderReturnsPartialUntranslatedChinese()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = new ProjectWorkspace(root, new ProjectMetadata { Title = "Pipeline Completeness Test" });
            IDictionaryService dictionaryService = new FileSystemDictionaryService(Path.Combine(root, "global-dictionaries"));
            var provider = new PartialChineseThenValidProvider();
            var profile = new ProviderProfile
            {
                ProviderId = PartialChineseThenValidProvider.Id,
                ModelId = "test-model",
                KeyPool = [new ProviderKey { DisplayName = "Primary", Priority = 1, EncryptedSecretReference = "key" }]
            };
            var pipeline = new ProviderTranslationPipeline(
                dictionaryService,
                new TranslationPromptBuilder(),
                new TranslationOutputValidator(dictionaryService),
                new ProviderResolver(new ProviderRegistry([provider])),
                new ProviderKeySelector(),
                new InMemoryProviderProfileService(profile),
                new InMemorySettingsService());
            var source = string.Concat(Enumerable.Repeat("凌峰看着师娘走进大厅，众人屏息凝神。", 20));

            var result = await pipeline.TranslateSegmentAsync(new TranslationPipelineRequest
            {
                Workspace = workspace,
                SourceText = source,
                ProviderProfile = profile
            });

            result.Attempts.Should().Be(2);
            result.TranslatedText.Should().Contain("Lăng Phong");
            result.Warnings.Should().Contain(warning => warning.Contains("Chinese source character", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task TranslateSegmentAsync_Should_RunOpenAiCompatibleLocalProfileWithoutKey()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = new ProjectWorkspace(root, new ProjectMetadata { Title = "Local Pipeline Test" });
            IDictionaryService dictionaryService = new FileSystemDictionaryService(Path.Combine(root, "global-dictionaries"));
            var profile = new ProviderProfile
            {
                ProviderId = "openai",
                Name = "Ollama Local",
                ModelId = "local-model",
                SettingsJson = """{"baseUrl":"http://localhost:11434/v1","apiKeyRequired":false}"""
            };
            var provider = new LocalKeylessProvider();
            var pipeline = new ProviderTranslationPipeline(
                dictionaryService,
                new TranslationPromptBuilder(),
                new TranslationOutputValidator(dictionaryService),
                new ProviderResolver(new ProviderRegistry([provider])),
                new ProviderKeySelector(),
                new InMemoryProviderProfileService(profile),
                new InMemorySettingsService());

            var result = await pipeline.TranslateSegmentAsync(new TranslationPipelineRequest
            {
                Workspace = workspace,
                SourceText = "Plain text.",
                ProviderProfile = profile
            });

            result.TranslatedText.Should().Be("Plain text.");
            provider.LastKeyReference.Should().BeNull();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task TranslateSegmentAsync_Should_NotSendPromptToMachineTranslationProvider()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = new ProjectWorkspace(root, new ProjectMetadata { Title = "Machine Pipeline Test" });
            IDictionaryService dictionaryService = new FileSystemDictionaryService(Path.Combine(root, "global-dictionaries"));
            var profile = new ProviderProfile
            {
                ProviderId = PromptlessMachineProvider.Id,
                Name = "Machine Translate",
                Category = ProviderCategory.MachineTranslation,
                ModelId = "machine",
                KeyPool = [new ProviderKey { DisplayName = "Primary", Priority = 1, EncryptedSecretReference = "key" }]
            };
            var promptProfile = new PromptProfile
            {
                SourceLanguage = "zh-CN",
                TargetLanguage = "vi-VN",
                StylePrompt = "Use novel prose.",
                TerminologyRules = "Keep names consistent."
            };
            var provider = new PromptlessMachineProvider();
            var pipeline = new ProviderTranslationPipeline(
                dictionaryService,
                new TranslationPromptBuilder(),
                new TranslationOutputValidator(dictionaryService),
                new ProviderResolver(new ProviderRegistry([provider])),
                new ProviderKeySelector(),
                new InMemoryProviderProfileService(profile),
                new InMemorySettingsService());

            var result = await pipeline.TranslateSegmentAsync(new TranslationPipelineRequest
            {
                Workspace = workspace,
                SourceText = "Plain text.",
                ProviderProfile = profile,
                PromptProfile = promptProfile
            });

            result.TranslatedText.Should().Be("Plain text.");
            result.Prompt.FullPrompt.Should().BeEmpty();
            provider.LastRequestPrompt.Should().BeEmpty();
            provider.LastMetadata.Should().ContainKey("promptMode").WhoseValue.Should().Be("MachineTranslation");
            provider.LastMetadata.Should().ContainKey("sourceLanguage").WhoseValue.Should().Be("zh-CN");
            provider.LastMetadata.Should().ContainKey("targetLanguage").WhoseValue.Should().Be("vi-VN");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Pipeline.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "dictionaries"));
        return root;
    }

    private sealed class RetryThenValidProvider : ITranslationProvider
    {
        public const string Id = "retry.valid";

        private int _attempts;

        public string LastRequestPrompt { get; private set; } = string.Empty;

        public string LastRequestSource { get; private set; } = string.Empty;

        public ProviderDescriptor Descriptor { get; } = new(
            Id,
            "Retry Then Valid",
            ProviderCategory.Ai,
            ProviderCapability.Translation);

        public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ProviderConnectionResult(true, "ok"));
        }

        public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            _attempts++;
            LastRequestPrompt = request.Prompt;
            LastRequestSource = request.SourceText;

            return Task.FromResult(new TranslationProviderResponse
            {
                TranslatedText = _attempts == 1
                    ? "Here is the translation: Tiêu Viêm nhìn Vân Lam Tông."
                    : "[CHAR_0001] nhìn Vân Lam Tông."
            });
        }
    }

    private sealed class EmptyThenValidProvider : ITranslationProvider
    {
        public const string Id = "empty.valid";

        private int _attempts;

        public ProviderDescriptor Descriptor { get; } = new(
            Id,
            "Empty Then Valid",
            ProviderCategory.Ai,
            ProviderCapability.Translation);

        public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ProviderConnectionResult(true, "ok"));
        }

        public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            _attempts++;
            return Task.FromResult(new TranslationProviderResponse
            {
                TranslatedText = _attempts == 1 ? string.Empty : request.SourceText
            });
        }
    }

    private sealed class PartialChineseThenValidProvider : ITranslationProvider
    {
        public const string Id = "partial.chinese.valid";

        private int _attempts;

        public ProviderDescriptor Descriptor { get; } = new(Id, "Partial Chinese Then Valid", ProviderCategory.Ai, ProviderCapability.Translation);

        public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ProviderConnectionResult(true, "ok"));
        }

        public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            _attempts++;
            return Task.FromResult(new TranslationProviderResponse
            {
                TranslatedText = _attempts == 1
                    ? string.Concat(Enumerable.Repeat("凌峰看着师娘。", 8))
                    : string.Concat(Enumerable.Repeat("Lăng Phong nhìn sư nương bước vào đại sảnh, mọi người nín thở dõi theo. ", 12))
            });
        }
    }

    private sealed class RateLimitThenValidProvider : ITranslationProvider
    {
        public const string Id = "rate-limit.valid";
        private readonly Guid _rateLimitedKeyId;

        public RateLimitThenValidProvider(Guid rateLimitedKeyId)
        {
            _rateLimitedKeyId = rateLimitedKeyId;
        }

        public ProviderDescriptor Descriptor { get; } = new(Id, "Rate Limit Then Valid", ProviderCategory.Ai, ProviderCapability.Translation);

        public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ProviderConnectionResult(true, "ok"));
        }

        public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            if (request.KeyReference?.Id == _rateLimitedKeyId)
            {
                throw new ProviderRequestException(ProviderFailureKind.RateLimit, "rate limited");
            }

            return Task.FromResult(new TranslationProviderResponse { TranslatedText = request.SourceText });
        }
    }

    private sealed class LocalKeylessProvider : ITranslationProvider
    {
        public ProviderKey? LastKeyReference { get; private set; }

        public ProviderDescriptor Descriptor { get; } = new("openai", "OpenAI Compatible", ProviderCategory.Ai, ProviderCapability.Translation);

        public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ProviderConnectionResult(true, "ok"));
        }

        public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            LastKeyReference = request.KeyReference;
            return Task.FromResult(new TranslationProviderResponse { TranslatedText = request.SourceText });
        }
    }

    private sealed class PromptlessMachineProvider : ITranslationProvider
    {
        public const string Id = "machine.promptless";

        public string LastRequestPrompt { get; private set; } = string.Empty;

        public IReadOnlyDictionary<string, string> LastMetadata { get; private set; } = new Dictionary<string, string>();

        public ProviderDescriptor Descriptor { get; } = new(Id, "Promptless Machine", ProviderCategory.MachineTranslation, ProviderCapability.Translation);

        public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ProviderConnectionResult(true, "ok"));
        }

        public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            LastRequestPrompt = request.Prompt;
            LastMetadata = request.Metadata;
            return Task.FromResult(new TranslationProviderResponse { TranslatedText = request.SourceText });
        }
    }

    private sealed class InMemoryProviderProfileService : IProviderProfileService
    {
        public InMemoryProviderProfileService(ProviderProfile profile)
        {
            Profile = profile;
        }

        public ProviderProfile Profile { get; private set; }

        public Task<IReadOnlyList<ProviderProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ProviderProfile>>([Profile]);

        public Task<ProviderProfile> SaveProfileAsync(ProviderProfile profile, CancellationToken cancellationToken = default)
        {
            Profile = profile;
            return Task.FromResult(Profile);
        }

        public Task<ProviderProfile> AddProtectedKeyAsync(Guid profileId, string displayName, string secret, int priority, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProviderProfile> DeleteKeyAsync(Guid profileId, Guid keyId, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task DeleteProfileAsync(Guid profileId, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProviderProfile> SaveApiProfileAsync(string providerId, string name, string modelId, string baseUrl, double? temperature = null, int? maxOutputTokens = null, bool apiKeyRequired = true, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<ProviderProfile> SaveApiProfileAsync(Guid? profileId, string providerId, string name, string modelId, string baseUrl, double? temperature = null, int? maxOutputTokens = null, bool apiKeyRequired = true, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProviderProfile> SaveOpenAiCompatibleProfileAsync(string name, string modelId, string baseUrl, double? temperature = null, int? maxOutputTokens = null, bool apiKeyRequired = true, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProviderProfile> MarkKeyUsedAsync(Guid profileId, Guid keyId, DateTimeOffset usedAtUtc, CancellationToken cancellationToken = default)
        {
            Profile = Profile with
            {
                KeyPool = Profile.KeyPool.Select(key => key.Id == keyId ? key with { LastUsedAtUtc = usedAtUtc, LastError = string.Empty } : key).ToList()
            };
            return Task.FromResult(Profile);
        }

        public Task<ProviderProfile> MarkKeyFailedAsync(Guid profileId, Guid keyId, string error, DateTimeOffset cooldownUntilUtc, CancellationToken cancellationToken = default)
        {
            Profile = Profile with
            {
                KeyPool = Profile.KeyPool.Select(key => key.Id == keyId ? key with { LastError = error, CooldownUntilUtc = cooldownUntilUtc } : key).ToList()
            };
            return Task.FromResult(Profile);
        }
    }

    private sealed class InMemorySettingsService : IAppSettingsService
    {
        public AppSettings Settings { get; init; } = new();

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Settings);
        }

        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task ResetAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
