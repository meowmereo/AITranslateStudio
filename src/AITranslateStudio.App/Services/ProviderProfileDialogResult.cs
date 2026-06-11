namespace AITranslateStudio.App.Services;

public sealed record ProviderProfileDialogResult(
    string ProviderId,
    string Name,
    string ModelId,
    string BaseUrl,
    double? Temperature,
    int? MaxOutputTokens);
