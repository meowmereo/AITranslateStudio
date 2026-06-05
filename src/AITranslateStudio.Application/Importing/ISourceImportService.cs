namespace AITranslateStudio.Application.Importing;

public interface ISourceImportService
{
    Task<ImportResult> ImportAsync(ImportSourceRequest request, CancellationToken cancellationToken = default);
}
