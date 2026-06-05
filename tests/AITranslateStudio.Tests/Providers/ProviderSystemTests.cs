using AITranslateStudio.Application;
using AITranslateStudio.Application.Providers;
using AITranslateStudio.Core.Providers;
using AITranslateStudio.Providers;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace AITranslateStudio.Tests.Providers;

public sealed class ProviderSystemTests
{
    [Fact]
    public async Task MockProvider_Should_TranslateWithCustomModelId()
    {
        var services = new ServiceCollection()
            .AddApplicationServices()
            .AddProviderServices();

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IProviderRegistry>();
        var mockProvider = registry.GetProvider("mock.ai");

        var response = await mockProvider.TranslateAsync(new TranslationProviderRequest
        {
            SourceText = "hello",
            Profile = new ProviderProfile
            {
                ProviderId = "mock.ai",
                ModelId = "custom-model"
            }
        });

        response.TranslatedText.Should().Be("[mock:custom-model] hello");
    }

    [Fact]
    public void ProviderRegistry_Should_ListRegisteredProviders()
    {
        var services = new ServiceCollection()
            .AddApplicationServices()
            .AddProviderServices();

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IProviderRegistry>();

        registry.GetProviders().Should().Contain(descriptor => descriptor.ProviderId == "mock.ai" && descriptor.Category == ProviderCategory.Ai);
        registry.GetProviders().Should().Contain(descriptor => descriptor.ProviderId == "mock.mt" && descriptor.Category == ProviderCategory.MachineTranslation);
    }

    [Fact]
    public async Task MockMachineTranslationProvider_Should_TranslateWithoutAiCategory()
    {
        var services = new ServiceCollection()
            .AddApplicationServices()
            .AddProviderServices();

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IProviderRegistry>();
        var mockProvider = registry.GetProvider("mock.mt");

        var response = await mockProvider.TranslateAsync(new TranslationProviderRequest
        {
            SourceText = "hello",
            Profile = new ProviderProfile
            {
                ProviderId = "mock.mt",
                Category = ProviderCategory.MachineTranslation,
                ModelId = "mt-model"
            }
        });

        response.TranslatedText.Should().Be("[mock-mt] hello");
    }

    [Fact]
    public void ProviderKeySelector_Should_SelectFirstEnabledKeyByPriorityAndSkipFailedKeys()
    {
        var firstKey = new ProviderKeyReference { DisplayName = "First", Priority = 1 };
        var secondKey = new ProviderKeyReference { DisplayName = "Second", Priority = 2 };
        var disabledKey = new ProviderKeyReference { DisplayName = "Disabled", Priority = 0, IsEnabled = false };
        var profile = new ProviderProfile
        {
            KeyPool = [secondKey, disabledKey, firstKey]
        };
        var selector = new ProviderKeySelector();

        selector.SelectKey(profile).Should().Be(firstKey);
        selector.SelectKey(profile, new HashSet<Guid> { firstKey.Id }).Should().Be(secondKey);
    }
}
