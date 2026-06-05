namespace AITranslateStudio.Application.Providers;

public interface IProviderSecretProtector
{
    string Protect(string secret);

    string Unprotect(string protectedSecret);
}
