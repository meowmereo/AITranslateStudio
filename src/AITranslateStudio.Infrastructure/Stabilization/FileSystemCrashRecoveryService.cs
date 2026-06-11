using AITranslateStudio.Application.Stabilization;
using AITranslateStudio.Core.Stabilization;
using Newtonsoft.Json;

namespace AITranslateStudio.Infrastructure.Stabilization;

public sealed class FileSystemCrashRecoveryService : ICrashRecoveryService
{
    private readonly string _markerPath;

    public FileSystemCrashRecoveryService()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AITranslateStudio", "session.marker.json"))
    {
    }

    public FileSystemCrashRecoveryService(string markerPath)
    {
        _markerPath = markerPath;
    }

    public async Task<CrashRecoveryState> MarkApplicationStartAsync(CancellationToken cancellationToken = default)
    {
        var state = new CrashRecoveryState();

        if (File.Exists(_markerPath))
        {
            var json = await File.ReadAllTextAsync(_markerPath, cancellationToken).ConfigureAwait(false);
            var marker = JsonConvert.DeserializeObject<SessionMarker>(json);
            state = new CrashRecoveryState { PreviousSessionCrashed = true, PreviousStartTimeUtc = marker?.StartedAtUtc };
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_markerPath)!);
        await File.WriteAllTextAsync(_markerPath, JsonConvert.SerializeObject(new SessionMarker(DateTimeOffset.UtcNow), Formatting.Indented), cancellationToken).ConfigureAwait(false);
        return state;
    }

    public Task MarkCleanShutdownAsync(CancellationToken cancellationToken = default)
    {
        if (File.Exists(_markerPath))
        {
            File.Delete(_markerPath);
        }

        return Task.CompletedTask;
    }

    private sealed record SessionMarker(DateTimeOffset StartedAtUtc);
}
