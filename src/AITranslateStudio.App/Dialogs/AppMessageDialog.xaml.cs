using MaterialDesignThemes.Wpf;
using System.Windows;

namespace AITranslateStudio.App.Dialogs;

public partial class AppMessageDialog : Window
{
    public AppMessageDialog(string title, string message, AppMessageDialogKind kind, bool showCancel)
    {
        InitializeComponent();
        Title = title;
        TitleTextBlock.Text = title;
        MessageTextBlock.Text = message;
        CancelButton.Visibility = showCancel ? Visibility.Visible : Visibility.Collapsed;
        DialogIcon.Kind = kind switch
        {
            AppMessageDialogKind.Error => PackIconKind.AlertCircleOutline,
            AppMessageDialogKind.Warning => PackIconKind.AlertOutline,
            AppMessageDialogKind.Question => PackIconKind.HelpCircleOutline,
            _ => PackIconKind.InformationOutline
        };
    }

    public static void Show(Window? owner, string title, string message, AppMessageDialogKind kind)
    {
        var dialog = new AppMessageDialog(title, message, kind, showCancel: false)
        {
            Owner = owner
        };
        _ = dialog.ShowDialog();
    }

    public static bool Confirm(Window? owner, string title, string message)
    {
        var dialog = new AppMessageDialog(title, message, AppMessageDialogKind.Question, showCancel: true)
        {
            Owner = owner
        };
        return dialog.ShowDialog() == true;
    }

    private void Ok_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void Cancel_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}

public enum AppMessageDialogKind
{
    Info,
    Warning,
    Error,
    Question
}
