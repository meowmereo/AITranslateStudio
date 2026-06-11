using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Exporting;

namespace AITranslateStudio.Application.Exporting;

public interface IEpubExportService
{
    Task<TextExportResult> ExportAsync(ProjectWorkspace workspace, EpubExportOptions options, CancellationToken cancellationToken = default);
}
