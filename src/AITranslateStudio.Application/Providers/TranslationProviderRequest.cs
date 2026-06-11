using AITranslateStudio.Core.Providers;

namespace AITranslateStudio.Application.Providers;

public sealed record TranslationProviderRequest
{
    public string SourceText { get; init; } = string.Empty;

    public string Prompt { get; init; } = string.Empty;

    public ProviderProfile Profile { get; init; } = new();

    public ProviderKey? KeyReference { get; init; }

    public double? Temperature { get; init; }

    public int? MaxOutputTokens { get; init; }

    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();
}
