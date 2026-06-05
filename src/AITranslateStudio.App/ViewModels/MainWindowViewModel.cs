using AITranslateStudio.App.Services;
using AITranslateStudio.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows;

namespace AITranslateStudio.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private const double ExpandedSidebarWidth = 240;
    private const double CollapsedSidebarWidth = 0;

    [ObservableProperty]
    private ShellPageViewModel _currentPage;

    [ObservableProperty]
    private bool _isSidebarExpanded = true;

    [ObservableProperty]
    private double _sidebarWidth = ExpandedSidebarWidth;

    [ObservableProperty]
    private Visibility _sidebarTextVisibility = Visibility.Visible;

    [ObservableProperty]
    private Visibility _sidebarContentVisibility = Visibility.Visible;

    public MainWindowViewModel(INavigationService navigationService, IThemeService themeService)
    {
        Pages = new ObservableCollection<ShellPageViewModel>(navigationService.CreateMilestonePages());
        CurrentPage = Pages[0];
        themeService.Apply(AppTheme.Dark);
    }

    public ObservableCollection<ShellPageViewModel> Pages { get; }

    public string WindowTitle => ProductInfo.Name;

    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarExpanded = !IsSidebarExpanded;
        SidebarWidth = IsSidebarExpanded ? ExpandedSidebarWidth : CollapsedSidebarWidth;
        SidebarTextVisibility = IsSidebarExpanded ? Visibility.Visible : Visibility.Collapsed;
        SidebarContentVisibility = IsSidebarExpanded ? Visibility.Visible : Visibility.Collapsed;
    }

    [RelayCommand]
    private void Navigate(ShellPageViewModel page)
    {
        CurrentPage = page;
    }

    [RelayCommand]
    private void OpenSettings()
    {
        var settingsPage = Pages.First(page => page.Title == "Settings");
        Navigate(settingsPage);
    }

    [RelayCommand]
    private void ProjectPlaceholder()
    {
    }
}
