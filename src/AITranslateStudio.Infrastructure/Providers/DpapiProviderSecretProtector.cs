using AITranslateStudio.Application.Providers;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace AITranslateStudio.Infrastructure.Providers;

[SupportedOSPlatform("windows")]
public sealed class DpapiProviderSecretProtector : IProviderSecretProtector
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("AITranslateStudio.ProviderSecrets.v1");

    public string Protect(string secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new ArgumentException("Secret cannot be empty.", nameof(secret));
        }

        var secretBytes = Encoding.UTF8.GetBytes(secret);
        var protectedBytes = ProtectedData.Protect(secretBytes, Entropy, DataProtectionScope.CurrentUser);
        CryptographicOperations.ZeroMemory(secretBytes);
        return Convert.ToBase64String(protectedBytes);
    }

    public string Unprotect(string protectedSecret)
    {
        if (string.IsNullOrWhiteSpace(protectedSecret))
        {
            throw new ArgumentException("Protected secret cannot be empty.", nameof(protectedSecret));
        }

        var protectedBytes = Convert.FromBase64String(protectedSecret);
        var secretBytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);

        try
        {
            return Encoding.UTF8.GetString(secretBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secretBytes);
        }
    }
}
