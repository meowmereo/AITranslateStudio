using AITranslateStudio.Application.Prompts;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Application.Translation;
using AITranslateStudio.Core.Prompts;
using AITranslateStudio.Core.Translation;
using FluentAssertions;

namespace AITranslateStudio.Tests.Translation;

public sealed class TranslationConfigurationServiceTests
{
    [Fact]
    public async Task PromptProfileService_Should_SeedReusableDefaults()
    {
        var settings = new InMemorySettingsService();
        var service = new PromptProfileService(settings);

        var profiles = await service.EnsureDefaultProfilesAsync();

        profiles.Should().Contain(profile => profile.Name == "Chinese Xianxia Vietnamese");
        profiles.Should().Contain(profile => profile.Name == "Japanese Light Novel");
        profiles.Should().Contain(profile => profile.Name == "Adult Novel Less Restrictive");
        profiles.Should().AllSatisfy(profile => profile.CorePromptId.Should().Be("app.default.translate"));
    }

    [Fact]
    public async Task PromptProfileService_Should_SaveUserEditableStyleSeparateFromProvider()
    {
        var settings = new InMemorySettingsService();
        var service = new PromptProfileService(settings);

        var profile = await service.SaveProfileAsync(new PromptProfile
        {
            Name = "Smooth Vietnamese",
            StylePrompt = "Use smooth prose.",
            ReviewPrompt = "Review consistency.",
            PolishPrompt = "Polish the approved draft."
        });

        settings.Settings.PromptProfiles.Should().ContainSingle(saved => saved.Id == profile.Id && saved.StylePrompt == "Use smooth prose.");
        settings.Settings.ProviderProfiles.Should().BeEmpty();
    }

    [Fact]
    public async Task TranslationPresetService_Should_SaveProviderPromptAndWorkflowSettings()
    {
        var settings = new InMemorySettingsService();
        var service = new TranslationPresetService(settings);
        var providerId = Guid.NewGuid();
        var promptId = Guid.NewGuid();

        var preset = await service.SavePresetAsync(new TranslationPreset
        {
            Name = "Xianxia Auto",
            ProviderProfileId = providerId,
            PromptProfileId = promptId,
            SegmentTargetTokens = 1800,
            DictionarySettings = new DictionarySettings { UseProjectDictionary = true, UseContextHints = false }
        });

        settings.Settings.TranslationPresets.Should().ContainSingle(saved =>
            saved.Id == preset.Id
            && saved.ProviderProfileId == providerId
            && saved.PromptProfileId == promptId
            && saved.SegmentTargetTokens == 1800
            && !saved.DictionarySettings.UseContextHints);
    }

    [Fact]
    public async Task TranslationPresetService_Should_DeletePreset()
    {
        var settings = new InMemorySettingsService();
        var service = new TranslationPresetService(settings);
        var keep = await service.SavePresetAsync(new TranslationPreset { Name = "Keep" });
        var delete = await service.SavePresetAsync(new TranslationPreset { Name = "Delete" });

        await service.DeletePresetAsync(delete.Id);

        settings.Settings.TranslationPresets.Should().ContainSingle(preset => preset.Id == keep.Id);
        settings.Settings.TranslationPresets.Should().NotContain(preset => preset.Id == delete.Id);
    }

    private sealed class InMemorySettingsService : IAppSettingsService
    {
        public AppSettings Settings { get; set; } = new();

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Settings);
        }

        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            Settings = settings;
            return Task.CompletedTask;
        }

        public Task ResetAsync(CancellationToken cancellationToken = default)
        {
            Settings = new AppSettings();
            return Task.CompletedTask;
        }
    }
}
