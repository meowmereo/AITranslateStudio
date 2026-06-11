using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Stabilization;

namespace AITranslateStudio.Application.Stabilization;

public interface IAppLogService
{
    Task<IReadOnlyList<AppLogResult>> LoadRecentLogsAsync(ProjectWorkspace? workspace, CancellationToken cancellationToken = default);
}
