using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core.Providers;
using FluentAssertions;

namespace AITranslateStudio.Tests.Providers;

public sealed class ProviderProfileServiceTests
{
    [Fact]
    public async Task EnsureMockProfileAsync_Should_CreateMockProfileOnce()
    {
        var settingsService = new InMemorySettingsService();
        var service = new ProviderProfileService(settingsService, new FakeSecretProtector());

        var firstProfile = await service.EnsureMockProfileAsync("mock-model");
        var secondProfile = await service.EnsureMockProfileAsync("mock-model-2");

        firstProfile.Id.Should().Be(secondProfile.Id);
        settingsService.Settings.ProviderProfiles.Should().ContainSingle();
        settingsService.Settings.ProviderProfiles[0].ModelId.Should().Be("mock-model-2");
    }

    [Fact]
    public async Task AddProtectedKeyAsync_Should_StoreProtectedSecretReference()
    {
        var settingsService = new InMemorySettingsService();
        var service = new ProviderProfileService(settingsService, new FakeSecretProtector());
        var profile = await service.EnsureMockProfileAsync("mock-model");

        var updatedProfile = await service.AddProtectedKeyAsync(profile.Id, "Test Key", "plain-secret", 2);

        updatedProfile.KeyPool.Should().ContainSingle();
        updatedProfile.KeyPool[0].EncryptedSecretReference.Should().Be("protected:plain-secret");
        updatedProfile.KeyPool[0].EncryptedSecretReference.Should().NotBe("plain-secret");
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
    }
}
