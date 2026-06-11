using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core.Providers;
using FluentAssertions;

namespace AITranslateStudio.Tests.Providers;

public sealed class ProviderProfileServiceTests
{
    [Fact]
    public async Task SaveOpenAiCompatibleProfileAsync_Should_CreateRealApiProfile()
    {
        var settingsService = new InMemorySettingsService();
        var service = new ProviderProfileService(settingsService, new FakeSecretProtector());

        var firstProfile = await service.SaveOpenAiCompatibleProfileAsync("OpenAI", "model-a", "https://example.test/v1");
        var secondProfile = await service.SaveOpenAiCompatibleProfileAsync("OpenAI", "model-b", "https://example.test/v1/");

        firstProfile.Id.Should().Be(secondProfile.Id);
        settingsService.Settings.ProviderProfiles.Should().ContainSingle();
        settingsService.Settings.ProviderProfiles[0].ProviderId.Should().Be("openai");
        settingsService.Settings.ProviderProfiles[0].ModelId.Should().Be("model-b");
        settingsService.Settings.ProviderProfiles[0].SettingsJson.Should().Contain("https://example.test/v1");
    }

    [Fact]
    public async Task SaveApiProfileAsync_Should_CreateGeminiProfile()
    {
        var settingsService = new InMemorySettingsService();
        var service = new ProviderProfileService(settingsService, new FakeSecretProtector());

        var profile = await service.SaveApiProfileAsync("gemini", "Gemini", "gemini-model", "https://generativelanguage.googleapis.com/v1beta", 0.2, 8192);

        profile.ProviderId.Should().Be("gemini");
        profile.Category.Should().Be(ProviderCategory.Ai);
        profile.ModelId.Should().Be("gemini-model");
        profile.Temperature.Should().Be(0.2);
        profile.MaxOutputTokens.Should().Be(8192);
        settingsService.Settings.ProviderProfiles.Should().ContainSingle(saved => saved.ProviderId == "gemini");
    }

    [Fact]
    public async Task SaveApiProfileAsync_Should_CreateBaiduMachineTranslationProfile()
    {
        var settingsService = new InMemorySettingsService();
        var service = new ProviderProfileService(settingsService, new FakeSecretProtector());

        var profile = await service.SaveApiProfileAsync("baidu", "Baidu Translate", "general", "https://fanyi-api.baidu.com");

        profile.ProviderId.Should().Be("baidu");
        profile.Category.Should().Be(ProviderCategory.MachineTranslation);
        profile.ModelId.Should().Be("general");
        settingsService.Settings.ProviderProfiles.Should().ContainSingle(saved => saved.ProviderId == "baidu");
    }

    [Fact]
    public async Task AddProtectedKeyAsync_Should_StoreProtectedSecretReference()
    {
        var settingsService = new InMemorySettingsService();
        var service = new ProviderProfileService(settingsService, new FakeSecretProtector());
        var profile = await service.SaveOpenAiCompatibleProfileAsync("OpenAI", "model-a", "https://example.test/v1");

        var updatedProfile = await service.AddProtectedKeyAsync(profile.Id, "Test Key", "plain-secret", 2);

        updatedProfile.KeyPool.Should().ContainSingle();
        updatedProfile.KeyPool[0].EncryptedSecretReference.Should().Be("protected:plain-secret");
        updatedProfile.KeyPool[0].EncryptedSecretReference.Should().NotBe("plain-secret");
    }

    [Fact]
    public async Task DeleteProfileAsync_Should_RemoveProfileWithoutCallingProvider()
    {
        var settingsService = new InMemorySettingsService();
        var service = new ProviderProfileService(settingsService, new FakeSecretProtector());
        var profile = await service.SaveOpenAiCompatibleProfileAsync("Broken API", "bad-model", "https://example.test/v1");

        await service.DeleteProfileAsync(profile.Id);

        settingsService.Settings.ProviderProfiles.Should().BeEmpty();
    }

    private sealed class FakeSecretProtector : IProviderSecretProtector
    {
        public string Protect(string secret)
        {
            return $"protected:{secret}";
        }

        public string Unprotect(string protectedSecret)
        {
            return protectedSecret.Replace("protected:", string.Empty, StringComparison.Ordinal);
        }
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
