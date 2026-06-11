namespace AITranslateStudio.Application.Providers;

public sealed class ProviderRequestException : Exception
{
    public ProviderRequestException(ProviderFailureKind failureKind, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        FailureKind = failureKind;
    }

    public ProviderFailureKind FailureKind { get; }

    public bool ShouldTryNextKey => FailureKind is ProviderFailureKind.RateLimit or ProviderFailureKind.QuotaExceeded or ProviderFailureKind.Authentication;
}
