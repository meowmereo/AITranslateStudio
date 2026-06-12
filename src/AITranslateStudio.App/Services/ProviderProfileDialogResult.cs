namespace AITranslateStudio.App.Services;

public sealed record ProviderProfileDialogResult(
    Guid? ProfileId,
    string ProviderId,
    string Name,
    string ModelId,
    string BaseUrl,
    double? Temperature,
    int? MaxOutputTokens,
    bool ApiKeyRequired = true);
