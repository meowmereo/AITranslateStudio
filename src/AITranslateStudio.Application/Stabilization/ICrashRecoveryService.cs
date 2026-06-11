using AITranslateStudio.Core.Stabilization;

namespace AITranslateStudio.Application.Stabilization;

public interface ICrashRecoveryService
{
    Task<CrashRecoveryState> MarkApplicationStartAsync(CancellationToken cancellationToken = default);

    Task MarkCleanShutdownAsync(CancellationToken cancellationToken = default);
}
