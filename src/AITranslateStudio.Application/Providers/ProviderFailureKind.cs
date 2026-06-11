namespace AITranslateStudio.Application.Providers;

public enum ProviderFailureKind
{
    Unknown,
    RateLimit,
    QuotaExceeded,
    Authentication
}
