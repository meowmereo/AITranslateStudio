using AITranslateStudio.Application;
using AITranslateStudio.Core;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace AITranslateStudio.Tests;

public sealed class BootstrapTests
{
    [Fact]
    public void ProductInfo_Should_ExposeApplicationName()
    {
        ProductInfo.Name.Should().Be("AI Translate Studio");
    }

    [Fact]
    public void ApplicationServices_Should_RegisterWithoutFailure()
    {
        var services = new ServiceCollection();

        services.AddApplicationServices();

        using var provider = services.BuildServiceProvider();
        provider.Should().NotBeNull();
    }
}
