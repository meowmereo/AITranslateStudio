using AITranslateStudio.App.ViewModels;
using AITranslateStudio.Application.Settings;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace AITranslateStudio.App;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        StateChanged += OnWindowStateChanged;
    }

    private void TitleBar_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        DragMove();
    }

    private void Minimize_OnClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void ToggleSidebar_OnClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        viewModel.ToggleSidebarCommand.Execute(null);

        var animation = new DoubleAnimation
        {
            To = viewModel.SidebarWidth,
            Duration = TimeSpan.FromMilliseconds(180),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };

        SidebarPanel.BeginAnimation(WidthProperty, animation);
    }

    private void Maximize_OnClick(object sender, RoutedEventArgs e)
    {
        ToggleMaximize();
    }

    private void Close_OnClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private async void FileMenu_OnSubmenuOpened(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RefreshRecentProjectsAsync();
        }
    }

    private async void OpenRecentProjectMenu_OnSubmenuOpened(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RefreshRecentProjectsAsync();
        }
    }

    private void RecentProjectMenuItem_OnClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel ||
            sender is not MenuItem { DataContext: RecentProjectInfo recentProject })
        {
            return;
        }

        viewModel.OpenRecentProjectCommand.Execute(recentProject);
    }

    private void SelectableCheckBox_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel ||
            sender is not System.Windows.Controls.CheckBox checkBox)
        {
            return;
        }

        var row = checkBox.DataContext;
        if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
        {
            viewModel.ApplyRangeSelection(row, checkBox.IsChecked != true);
            e.Handled = true;
            return;
        }

        viewModel.RecordRangeSelectionAnchor(row);
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        MaximizeIcon.Kind = WindowState == WindowState.Maximized
            ? MaterialDesignThemes.Wpf.PackIconKind.WindowRestore
            : MaterialDesignThemes.Wpf.PackIconKind.WindowMaximize;
    }
}
