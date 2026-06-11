using AITranslateStudio.Application.Providers;
using AITranslateStudio.Application.Settings;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Infrastructure.Providers;
using FluentAssertions;

namespace AITranslateStudio.Tests.Providers;

public sealed class DevProviderProfileImportServiceTests
{
    [Fact]
    public async Task ImportDevProfilesAsync_Should_ImportProfilesAndProtectKeys()
    {
        var configPath = Path.Combine(Path.GetTempPath(), $"provider-config-{Guid.NewGuid():N}.json.md");
        await File.WriteAllTextAsync(configPath, """
        {
          "gemini": [gemini-key],
          "openai": [openai-key],
          "deepl": [deepl-key]
        }
        <!-- Baidu Translate Api
        APP ID：baidu-app-id
        KEY：baidu-secret -->
        """);
        var settingsService = new InMemorySettingsService();
        var service = new DevProviderProfileImportService(settingsService, new FakeSecretProtector());

        try
        {
            var result = await service.ImportDevProfilesAsync(configPath);

            result.ProfilesImported.Should().Be(4);
            result.KeysImported.Should().Be(4);
            settingsService.Settings.ProviderProfiles.Should().Contain(profile => profile.Name == "gemini" && profile.Category == ProviderCategory.Ai);
            settingsService.Settings.ProviderProfiles.Should().Contain(profile => profile.Name == "deepl" && profile.Category == ProviderCategory.MachineTranslation);
            settingsService.Settings.ProviderProfiles.SelectMany(profile => profile.KeyPool)
                .Should().OnlyContain(key => key.EncryptedSecretReference.StartsWith("protected:", StringComparison.Ordinal));
        }
        finally
        {
            File.Delete(configPath);
        }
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
