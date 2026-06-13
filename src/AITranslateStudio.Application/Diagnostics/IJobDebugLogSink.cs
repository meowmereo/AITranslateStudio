namespace AITranslateStudio.Application.Diagnostics;

public interface IJobDebugLogSink
{
    bool IsEnabled { get; set; }

    event EventHandler<JobDebugEvent>? EntryWritten;

    Task WriteAsync(JobDebugEvent entry, CancellationToken cancellationToken = default);

    void Clear();
}
