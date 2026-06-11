using AITranslateStudio.App.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AITranslateStudio.App.Dialogs;

public partial class ProviderKeyDialog : Window
{
    private readonly string _providerId;

    public ProviderKeyDialog(string providerId, string profileName)
    {
        InitializeComponent();
        _providerId = providerId;
        WindowTitleTextBlock.Text = $"Key - {profileName}";
        TitleTextBlock.Text = $"Add key for {profileName}";

        if (IsBaidu)
        {
            DescriptionTextBlock.Text = "Enter the Baidu Translate credentials from the Baidu console.";
            AppIdTextBox.Focus();
        }
        else
        {
            DescriptionTextBlock.Text = "Enter the provider API key.";
            AppIdLabel.Visibility = Visibility.Collapsed;
            AppIdTextBox.Visibility = Visibility.Collapsed;
            KeyLabel.Text = "API Key";
            Grid.SetRow(KeyLabel, 0);
            Grid.SetRow(KeyTextBox, 0);
            KeyTextBox.Focus();
        }
    }

    public ProviderKeyDialogResult? Result { get; private set; }

    private bool IsBaidu => string.Equals(_providerId, "baidu", StringComparison.OrdinalIgnoreCase);

    private void Save_OnClick(object sender, RoutedEventArgs e)
    {
        var key = KeyTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(key))
        {
            AppMessageDialog.Show(this, "Provider Key", "Key is required.", AppMessageDialogKind.Warning);
            return;
        }

        if (IsBaidu)
        {
            var appId = AppIdTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(appId))
            {
                AppMessageDialog.Show(this, "Provider Key", "APP ID is required.", AppMessageDialogKind.Warning);
                return;
            }

            Result = new ProviderKeyDialogResult($"{appId}:{key}");
        }
        else
        {
            Result = new ProviderKeyDialogResult(key);
        }

        DialogResult = true;
    }

    private void Cancel_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void TitleBar_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        DragMove();
    }

    private void Minimize_OnClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void Close_OnClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
