using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Prompts;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Application.Translation;
using AITranslateStudio.Core.Dictionaries;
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
            var pipeline = new ProviderTranslationPipeline(
                dictionaryService,
                new TranslationPromptBuilder(),
                new TranslationOutputValidator(dictionaryService),
                new ProviderRegistry([provider]),
                new ProviderKeySelector(),
                new InMemorySettingsService { Settings = new AppSettings { TranslationStylePrompt = "Use wuxia terminology." } });

            var result = await pipeline.TranslateSegmentAsync(new TranslationPipelineRequest
            {
                Workspace = workspace,
                SourceText = "萧炎望着云岚宗。",
                ProviderProfile = new ProviderProfile { ProviderId = RetryThenValidProvider.Id, ModelId = "test-model" }
            });

            result.TranslatedText.Should().Be("Tiêu Viêm nhìn Vân Lam Tông.");
            result.Attempts.Should().Be(2);
            result.ProtectedSourceText.Should().Contain("[CHAR_0001]");
            result.Prompt.FullPrompt.Should().Contain("Use wuxia terminology.");
            result.Prompt.DynamicGlossary.Should().Contain("萧炎=Tiêu Viêm");
            result.Prompt.DynamicGlossary.Should().Contain("云岚宗=Vân Lam Tông");
            provider.LastRequestPrompt.Should().Contain("# Core");
            provider.LastRequestSource.Should().Contain("[CHAR_0001]");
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
    }
}
