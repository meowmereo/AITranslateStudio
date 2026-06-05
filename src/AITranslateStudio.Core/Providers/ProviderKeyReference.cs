namespace AITranslateStudio.Core.Providers;

public sealed record ProviderKeyReference
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string DisplayName { get; init; } = string.Empty;

    public string EncryptedSecretReference { get; init; } = string.Empty;

    public bool IsEnabled { get; init; } = true;

    public int Priority { get; init; } = 1;

    public DateTimeOffset? LastUsedAtUtc { get; init; }
}
