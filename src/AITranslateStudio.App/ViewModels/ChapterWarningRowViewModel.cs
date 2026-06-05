using AITranslateStudio.Application.Chapters;

namespace AITranslateStudio.App.ViewModels;

public sealed class ChapterWarningRowViewModel
{
    public ChapterWarningRowViewModel(ChapterWarning warning)
    {
        Type = warning.Type.ToString();
        Message = warning.Message;
    }

    public string Type { get; }

    public string Message { get; }
}
