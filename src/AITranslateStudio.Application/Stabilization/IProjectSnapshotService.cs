using AITranslateStudio.Application.Projects;
using AITranslateStudio.Core.Stabilization;

namespace AITranslateStudio.Application.Stabilization;

public interface IProjectSnapshotService
{
    Task<ProjectSnapshotResult> CreateSnapshotAsync(ProjectWorkspace workspace, CancellationToken cancellationToken = default);
}
