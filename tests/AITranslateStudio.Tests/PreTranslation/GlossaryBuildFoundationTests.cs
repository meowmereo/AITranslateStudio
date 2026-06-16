using AITranslateStudio.Application.Dictionaries;
using AITranslateStudio.Application.PreTranslation;
using AITranslateStudio.Application.Projects;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Dictionaries;
using AITranslateStudio.Core.Glossary;
using AITranslateStudio.Core.Projects;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Core.TextAnalysis;
using AITranslateStudio.Infrastructure.Dictionaries;
using AITranslateStudio.Infrastructure.PreTranslation;
using FluentAssertions;

namespace AITranslateStudio.Tests.PreTranslation;

public sealed class GlossaryBuildFoundationTests
{
    [Fact]
    public async Task RepeatedPhraseAnalyzer_Should_ExtractRepeatedChinesePhraseCandidates()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            await CreateChapterAsync(workspace, "0001.txt", "林凡来到青云宗。\n林凡看着青云宗。\n青云宗弟子认识林凡。");
            var analyzer = new RepeatedPhraseAnalyzer();

            var candidates = await analyzer.AnalyzeAsync(workspace, new GlossaryBuildJobConfig
            {
                MinPhraseLength = 2,
                MaxPhraseLength = 3,
                MinOccurrences = 2,
                MaxCandidates = 20
            });

            candidates.Should().Contain(candidate => candidate.SourceText == "林凡" && candidate.OccurrenceCount == 3);
            candidates.Should().Contain(candidate => candidate.SourceText == "青云宗" && candidate.OccurrenceCount == 3);
            candidates.First(candidate => candidate.SourceText == "青云宗").SampleContexts.Should().NotBeEmpty();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RepeatedPhraseAnalyzer_Should_AnalyzeOnlySelectedChapterPaths()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var selectedPath = await CreateChapterAsync(workspace, "0001.txt", "林凡来到青云宗。\n林凡看着青云宗。");
            await CreateChapterAsync(workspace, "0002.txt", "韩立来到七玄门。\n韩立看着七玄门。");
            var analyzer = new RepeatedPhraseAnalyzer();

            var candidates = await analyzer.AnalyzeAsync(workspace, new GlossaryBuildJobConfig
            {
                ChapterSourceFilePaths = [selectedPath],
                MinPhraseLength = 2,
                MaxPhraseLength = 3,
                MinOccurrences = 2,
                MaxCandidates = 20
            });

            candidates.Should().Contain(candidate => candidate.SourceText == "林凡");
            candidates.Should().NotContain(candidate => candidate.SourceText == "韩立");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task PhraseCandidateFilter_Should_ExcludeExistingGlossaryAndPreferLongerNestedPhrases()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            IDictionaryService dictionaryService = new FileSystemDictionaryService(Path.Combine(root, "global-dictionaries"));
            await dictionaryService.SaveProjectEntriesAsync(workspace,
            [
                new DictionaryEntry { Source = "林凡", Target = "Lâm Phàm" }
            ]);
            var filter = new PhraseCandidateFilter(dictionaryService);

            var filtered = await filter.FilterAsync(workspace,
            [
                new PhraseCandidate { SourceText = "林凡", OccurrenceCount = 5, PhraseLength = 2, Score = 10 },
                new PhraseCandidate { SourceText = "青云", OccurrenceCount = 3, PhraseLength = 2, Score = 6 },
                new PhraseCandidate { SourceText = "青云宗", OccurrenceCount = 3, PhraseLength = 3, Score = 8 }
            ],
            new GlossaryBuildJobConfig
            {
                ExcludeExistingGlossaryEntries = true,
                MergeNestedPhrases = true
            });

            filtered.Select(candidate => candidate.SourceText).Should().BeEquivalentTo(["青云宗"]);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void GlossarySuggestionValidator_Should_ParseValidItemsAndMarkInvalidItems()
    {
        var validator = new GlossarySuggestionValidator();
        var candidates = new[]
        {
            new PhraseCandidate { SourceText = "林凡", OccurrenceCount = 5, SampleContexts = ["林凡缓缓睁开眼睛。"] },
            new PhraseCandidate { SourceText = "青云宗", OccurrenceCount = 3, SampleContexts = ["青云宗弟子看向林凡。"] }
        };

        var suggestions = validator.ValidateJson("project", "job",
            candidates,
            """
            [
              {
                "source": "林凡",
                "type": "CharacterName",
                "target": "Lâm Phàm",
                "strategy": "ProtectThenReplace",
                "confidence": 0.95,
                "note": "main character"
              },
              {
                "source": "不存在",
                "type": "BadType",
                "target": "",
                "strategy": "TranslateOnly",
                "confidence": 2
              }
            ]
            """);

        suggestions.Should().HaveCount(2);
        suggestions[0].Status.Should().Be(GlossarySuggestionStatus.Suggested);
        suggestions[0].TargetText.Should().Be("Lâm Phàm");
        suggestions[1].Status.Should().Be(GlossarySuggestionStatus.Error);
        suggestions[1].Note.Should().Contain("source does not match");
        suggestions[1].Note.Should().Contain("type is invalid");
        suggestions[1].Note.Should().Contain("confidence");
    }

    [Fact]
    public async Task AiGlossarySuggestionService_Should_SendCandidatesToProviderAndValidateJson()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var key = new ProviderKey { DisplayName = "Primary", EncryptedSecretReference = "key" };
            var profile = new ProviderProfile
            {
                Name = "AI",
                ProviderId = FakeGlossaryProvider.Id,
                ModelId = "test-model",
                KeyPool = [key]
            };
            var profileService = new InMemoryProviderProfileService(profile);
            var service = new AiGlossarySuggestionService(
                new ProviderResolver(new ProviderRegistry([new FakeGlossaryProvider()])),
                new ProviderKeySelector(),
                profileService,
                new GlossarySuggestionValidator());

            var suggestions = await service.SuggestAsync(
                workspace,
                new GlossaryBuildJobConfig { BatchSize = 10 },
                [new PhraseCandidate { SourceText = "林凡", OccurrenceCount = 5 }],
                profile);

            suggestions.Should().ContainSingle(suggestion =>
                suggestion.SourceText == "林凡"
                && suggestion.TargetText == "Lâm Phàm"
                && suggestion.Status == GlossarySuggestionStatus.Suggested);
            profileService.Profile.KeyPool[0].LastUsedAtUtc.Should().NotBeNull();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task AiGlossarySuggestionService_Should_SupportTranslateOnlyMode()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var key = new ProviderKey { DisplayName = "Primary", EncryptedSecretReference = "key" };
            var profile = new ProviderProfile
            {
                Name = "Machine",
                ProviderId = FakeTranslateOnlyProvider.Id,
                ModelId = "test-model",
                KeyPool = [key]
            };
            var service = new AiGlossarySuggestionService(
                new ProviderResolver(new ProviderRegistry([new FakeTranslateOnlyProvider()])),
                new ProviderKeySelector(),
                new InMemoryProviderProfileService(profile),
                new GlossarySuggestionValidator());

            var suggestions = await service.SuggestAsync(
                workspace,
                new GlossaryBuildJobConfig { UseAiClassification = false },
                [new PhraseCandidate { SourceText = "青云宗", OccurrenceCount = 4 }],
                profile);

            suggestions.Should().ContainSingle(suggestion =>
                suggestion.SourceText == "青云宗"
                && suggestion.TargetText == "Thanh Vân Tông"
                && suggestion.Type == GlossaryEntryType.Unknown
                && suggestion.Strategy == GlossaryStrategy.TranslateOnly
                && suggestion.Status == GlossarySuggestionStatus.Suggested);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task AiGlossarySuggestionService_Should_RunLocalOpenAiCompatibleProfileWithoutKey()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var provider = new FakeLocalOpenAiGlossaryProvider();
            var profile = new ProviderProfile
            {
                Name = "Ollama Local",
                ProviderId = "openai",
                ModelId = "local-model",
                SettingsJson = """{"baseUrl":"http://localhost:11434/v1","apiKeyRequired":false}"""
            };
            var service = new AiGlossarySuggestionService(
                new ProviderResolver(new ProviderRegistry([provider])),
                new ProviderKeySelector(),
                new InMemoryProviderProfileService(profile),
                new GlossarySuggestionValidator());

            var suggestions = await service.SuggestAsync(
                workspace,
                new GlossaryBuildJobConfig { BatchSize = 10 },
                [new PhraseCandidate { SourceText = "林凡", OccurrenceCount = 5 }],
                profile);

            suggestions.Should().ContainSingle(suggestion => suggestion.SourceText == "林凡" && suggestion.TargetText == "Lâm Phàm");
            provider.LastKeyReference.Should().BeNull();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task FileSystemGlossarySuggestionStore_Should_PersistSuggestions()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var store = new FileSystemGlossarySuggestionStore();
            var suggestion = new GlossarySuggestion
            {
                SourceText = "林凡",
                TargetText = "Lâm Phàm",
                Type = GlossaryEntryType.CharacterName,
                Strategy = GlossaryStrategy.ProtectThenReplace,
                Status = GlossarySuggestionStatus.Approved,
                OccurrenceCount = 5
            };

            await store.SaveAsync(workspace, [suggestion]);
            var loaded = await store.LoadAsync(workspace);

            loaded.Should().ContainSingle(item =>
                item.SourceText == "林凡"
                && item.TargetText == "Lâm Phàm"
                && item.Status == GlossarySuggestionStatus.Approved);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task FileSystemCustomGlossaryStore_Should_SaveUpdateAndDeleteGlossary()
    {
        var root = CreateProjectRoot();

        try
        {
            var workspace = CreateWorkspace(root);
            var store = new FileSystemCustomGlossaryStore();
            var saved = await store.SaveAsync(workspace, new CustomGlossary
            {
                Name = "Main Cast",
                Entries =
                [
                    new CustomGlossaryEntry { RawText = " 林凡 ", TargetText = " Lâm Phàm ", Tag = " mainchar1 " },
                    new CustomGlossaryEntry { RawText = "青云宗", TargetText = "Thanh Vân Tông", Tag = "<sect>" },
                    new CustomGlossaryEntry { RawText = " ", TargetText = "ignored", Tag = "ignored" }
                ]
            });

            saved.Entries.Should().HaveCount(2);
            saved.Entries.Should().Contain(entry => entry.RawText == "林凡" && entry.TargetText == "Lâm Phàm" && entry.Tag == "mainchar1");
            saved.Entries.Should().Contain(entry => entry.RawText == "青云宗" && entry.Tag == "sect");

            var updated = await store.SaveAsync(workspace, saved with
            {
                Entries = [saved.Entries[0] with { TargetText = "Lam Pham" }]
            });
            var loaded = await store.LoadAsync(workspace, updated.Id);

            loaded.Should().NotBeNull();
            loaded!.Entries.Should().ContainSingle(entry => entry.RawText == "林凡" && entry.TargetText == "Lam Pham");

            await store.DeleteAsync(workspace, updated.Id);
            var all = await store.LoadAllAsync(workspace);

            all.Should().BeEmpty();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void GlossaryApplyService_Should_ApplyLongestMatchesAndReportSkippedOverlaps()
    {
        var service = new GlossaryApplyService();
        var glossary = new CustomGlossary
        {
            Entries =
            [
                new CustomGlossaryEntry { RawText = "青云", TargetText = "Thanh Vân", Tag = "place" },
                new CustomGlossaryEntry { RawText = "青云宗", TargetText = "Thanh Vân Tông", Tag = "sect" }
            ]
        };

        var result = service.Apply("林凡来到青云宗。", glossary, new GlossaryApplyOptions());
        var restored = service.Restore("Lâm Phàm đến <sect>.", result, new GlossaryApplyOptions());

        result.AppliedText.Should().Be("林凡来到<sect>。");
        result.Matches.Should().ContainSingle(match => match.RawText == "青云宗");
        result.SkippedOverlaps.Should().ContainSingle(match => match.RawText == "青云");
        restored.Should().Be("Lâm Phàm đến Thanh Vân Tông.");
    }

    [Fact]
    public void GlossaryApplyService_Should_SupportDirectTargetReplacement()
    {
        var service = new GlossaryApplyService();
        var glossary = new CustomGlossary
        {
            Entries =
            [
                new CustomGlossaryEntry { RawText = "林凡", TargetText = "Lâm Phàm", Tag = "mainchar1" }
            ]
        };

        var result = service.Apply("林凡来到青云宗。", glossary, new GlossaryApplyOptions { ReplaceRawWithTags = false });
        var restored = service.Restore(result.AppliedText, result, new GlossaryApplyOptions { ReplaceRawWithTags = false });

        result.AppliedText.Should().Be("Lâm Phàm来到青云宗。");
        result.RestoreMap.Should().BeEmpty();
        restored.Should().Be(result.AppliedText);
    }

    [Fact]
    public void GlossaryApplyService_Should_RespectEntryStrategy()
    {
        var service = new GlossaryApplyService();
        var glossary = new CustomGlossary
        {
            Entries =
            [
                new CustomGlossaryEntry { RawText = "林凡", TargetText = "Lâm Phàm", Tag = "mainchar1", Strategy = GlossaryStrategy.ProtectThenReplace },
                new CustomGlossaryEntry { RawText = "青云宗", TargetText = "Thanh Vân Tông", Tag = "sect", Strategy = GlossaryStrategy.PromptOnly },
                new CustomGlossaryEntry { RawText = "禁词", TargetText = "Ignored", Tag = "ignored", Strategy = GlossaryStrategy.Ignore }
            ]
        };

        var result = service.Apply("林凡来到青云宗，看到禁词。", glossary, new GlossaryApplyOptions());

        result.AppliedText.Should().Contain("<mainchar1>");
        result.AppliedText.Should().Contain("青云宗");
        result.AppliedText.Should().Contain("禁词");
        result.Matches.Should().ContainSingle(match => match.RawText == "林凡");
    }

    [Fact]
    public void GlossaryApplyService_Should_CreateUniqueTokensForDuplicateTags()
    {
        var service = new GlossaryApplyService();
        var glossary = new CustomGlossary
        {
            Entries =
            [
                new CustomGlossaryEntry { RawText = "林凡", TargetText = "Lâm Phàm", Tag = "name" },
                new CustomGlossaryEntry { RawText = "韩立", TargetText = "Hàn Lập", Tag = "name" }
            ]
        };

        var result = service.Apply("林凡见到韩立。", glossary, new GlossaryApplyOptions());
        var restored = service.Restore("Có <name> và <name_2>.", result, new GlossaryApplyOptions());

        result.AppliedText.Should().Contain("<name>");
        result.AppliedText.Should().Contain("<name_2>");
        restored.Should().Be("Có Lâm Phàm và Hàn Lập.");
    }

    private static async Task<string> CreateChapterAsync(ProjectWorkspace workspace, string fileName, string text)
    {
        var path = Path.Combine(workspace.RootPath, "source", "chapters", fileName);
        await File.WriteAllTextAsync(path, text);
        return path;
    }

    private static ProjectWorkspace CreateWorkspace(string root)
    {
        return new ProjectWorkspace(root, new ProjectMetadata { Title = "Glossary Test" });
    }

    private static string CreateProjectRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "AITranslateStudio.Tests", Guid.NewGuid().ToString("N"), "Glossary.ntproj");
        Directory.CreateDirectory(Path.Combine(root, "source", "chapters"));
        Directory.CreateDirectory(Path.Combine(root, "dictionaries"));
        return root;
    }

    private sealed class FakeGlossaryProvider : ITranslationProvider
    {
        public const string Id = "fake.glossary";

        public ProviderDescriptor Descriptor { get; } = new(Id, "Fake Glossary", ProviderCategory.Ai, ProviderCapability.Translation);

        public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ProviderConnectionResult(true, "ok"));
        }

        public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            request.SourceText.Should().Contain("林凡");
            return Task.FromResult(new TranslationProviderResponse
            {
                TranslatedText = """
                [
                  {
                    "source": "林凡",
                    "type": "CharacterName",
                    "target": "Lâm Phàm",
                    "strategy": "ProtectThenReplace",
                    "confidence": 0.9,
                    "note": "character"
                  }
                ]
                """
            });
        }
    }

    private sealed class FakeTranslateOnlyProvider : ITranslationProvider
    {
        public const string Id = "fake.translate-only";

        public ProviderDescriptor Descriptor { get; } = new(Id, "Fake Translate Only", ProviderCategory.MachineTranslation, ProviderCapability.Translation);

        public Task<ProviderConnectionResult> TestConnectionAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ProviderConnectionResult(true, "ok"));
        }

        public Task<TranslationProviderResponse> TranslateAsync(TranslationProviderRequest request, CancellationToken cancellationToken = default)
        {
            request.SourceText.Should().Be("青云宗");
            return Task.FromResult(new TranslationProviderResponse
            {
                TranslatedText = "Thanh Vân Tông"
            });
        }
    }

    private sealed class FakeLocalOpenAiGlossaryProvider : ITranslationProvider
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
            return Task.FromResult(new TranslationProviderResponse
            {
                TranslatedText = """
                [
                  {
                    "source": "林凡",
                    "type": "CharacterName",
                    "target": "Lâm Phàm",
                    "strategy": "ProtectThenReplace",
                    "confidence": 0.9
                  }
                ]
                """
            });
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
        public Task<ProviderProfile> SaveProfileAsync(ProviderProfile profile, CancellationToken cancellationToken = default) => throw new NotSupportedException();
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
                KeyPool = Profile.KeyPool.Select(key => key.Id == keyId ? key with { LastUsedAtUtc = usedAtUtc } : key).ToArray()
            };
            return Task.FromResult(Profile);
        }

        public Task<ProviderProfile> MarkKeyFailedAsync(Guid profileId, Guid keyId, string error, DateTimeOffset cooldownUntilUtc, CancellationToken cancellationToken = default)
        {
            Profile = Profile with
            {
                KeyPool = Profile.KeyPool.Select(key => key.Id == keyId ? key with { LastError = error, CooldownUntilUtc = cooldownUntilUtc } : key).ToArray()
            };
            return Task.FromResult(Profile);
        }
    }
}
