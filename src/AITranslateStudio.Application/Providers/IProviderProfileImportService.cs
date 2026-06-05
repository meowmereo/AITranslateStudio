namespace AITranslateStudio.Application.Providers;

public interface IProviderProfileImportService
{
    Task<ProviderProfileImportResult> ImportDevProfilesAsync(string filePath, CancellationToken cancellationToken = default);
}
