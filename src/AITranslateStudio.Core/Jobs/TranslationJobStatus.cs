namespace AITranslateStudio.Core.Jobs;

public enum TranslationJobStatus
{
    Pending = 0,
    Running = 1,
    Paused = 2,
    Completed = 3,
    Failed = 4,
    Cancelled = 5
}
