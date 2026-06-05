using AITranslateStudio.App.ViewModels;

namespace AITranslateStudio.App.Services;

public interface INavigationService
{
    IReadOnlyList<ShellPageViewModel> CreateMilestonePages();
}
