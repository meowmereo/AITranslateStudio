namespace AITranslateStudio.Core.Providers;

public sealed record ProviderKey
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string DisplayName { get; init; } = string.Empty;

    public string EncryptedSecretReference { get; init; } = string.Empty;

    public bool IsEnabled { get; init; } = true;

    public int Priority { get; init; } = 1;

    public DateTimeOffset? CooldownUntilUtc { get; init; }

    public DateTimeOffset? LastUsedAtUtc { get; init; }

    public string LastError { get; init; } = string.Empty;
}
