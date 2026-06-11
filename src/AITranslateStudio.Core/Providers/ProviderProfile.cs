namespace AITranslateStudio.Core.Providers;

public sealed record ProviderProfile
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string Name { get; init; } = string.Empty;

    public string ProviderId { get; init; } = string.Empty;

    public ProviderCategory Category { get; init; }

    public string ModelId { get; init; } = string.Empty;

    public bool IsEnabled { get; init; } = true;

    public int Priority { get; init; } = 1;

    public IReadOnlyList<ProviderKey> KeyPool { get; init; } = [];

    public double? Temperature { get; init; }

    public int? MaxOutputTokens { get; init; }

    public string ExtraProviderSettingsJson { get; init; } = "{}";

    public string SettingsJson { get; init; } = "{}";

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
