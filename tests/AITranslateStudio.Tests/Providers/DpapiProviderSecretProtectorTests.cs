using AITranslateStudio.Infrastructure.Providers;
using FluentAssertions;
using System.Runtime.Versioning;

namespace AITranslateStudio.Tests.Providers;

public sealed class DpapiProviderSecretProtectorTests
{
    [Fact]
    [SupportedOSPlatform("windows")]
    public void Protect_Should_NotReturnPlaintextAndUnprotectShouldRestoreSecret()
    {
        var protector = new DpapiProviderSecretProtector();
        const string secret = "test-secret-value";

        var protectedSecret = protector.Protect(secret);
        var unprotectedSecret = protector.Unprotect(protectedSecret);

        protectedSecret.Should().NotBe(secret);
        protectedSecret.Should().NotContain(secret);
        unprotectedSecret.Should().Be(secret);
    }
}
