namespace AITranslateStudio.Application.Providers;

public sealed record ProviderConnectionResult(
    bool IsSuccessful,
    string Message);
