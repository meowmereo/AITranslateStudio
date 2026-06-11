using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Exporting;

namespace AITranslateStudio.Application.Exporting;

public interface ITextExportService
{
    Task<TextExportResult> ExportAsync(ProjectWorkspace workspace, TextExportOptions options, CancellationToken cancellationToken = default);
}
