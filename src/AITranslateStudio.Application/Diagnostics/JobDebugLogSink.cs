namespace AITranslateStudio.Application.Diagnostics;

public sealed class JobDebugLogSink : IJobDebugLogSink
{
    public bool IsEnabled { get; set; }

    public event EventHandler<JobDebugEvent>? EntryWritten;

    public Task WriteAsync(JobDebugEvent entry, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
        {
            return Task.CompletedTask;
        }

        EntryWritten?.Invoke(this, entry);
        return Task.CompletedTask;
    }

    public void Clear()
    {
        EntryWritten?.Invoke(this, new JobDebugEvent
        {
            Category = "debug",
            Message = "Debug console cleared."
        });
    }
}
