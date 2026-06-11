using AITranslateStudio.App.Services;
using AITranslateStudio.Core.Providers;
using System.Windows;

namespace AITranslateStudio.App.Dialogs;

public partial class ProviderProfileDialog : Window
{
    private const string OpenAiBaseUrl = "https://api.openai.com/v1";

    private const string GeminiBaseUrl = "https://generativelanguage.googleapis.com/v1beta";

    private const string BaiduBaseUrl = "https://fanyi-api.baidu.com";

    public ProviderProfileDialog(IReadOnlyList<ProviderCatalog> catalogs, ProviderProfileDialogResult initialValue)
    {
        InitializeComponent();
        ProviderComboBox.ItemsSource = catalogs.Where(catalog => !catalog.IsSimulation).ToList();
        ProviderComboBox.SelectionChanged += ProviderComboBox_OnSelectionChanged;
        ProviderComboBox.SelectedValue = initialValue.ProviderId;
        NameTextBox.Text = initialValue.Name;
        BaseUrlTextBox.Text = initialValue.BaseUrl;
        ModelIdTextBox.Text = initialValue.ModelId;
        TemperatureTextBox.Text = initialValue.Temperature?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        MaxOutputTokensTextBox.Text = initialValue.MaxOutputTokens?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;

        if (ProviderComboBox.SelectedItem is null && ProviderComboBox.Items.Count > 0)
        {
            ProviderComboBox.SelectedIndex = 0;
        }
    }

    public ProviderProfileDialogResult? Result { get; private set; }

    private void Save_OnClick(object sender, RoutedEventArgs e)
    {
        var providerId = ProviderComboBox.SelectedValue?.ToString() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(providerId)
            || string.IsNullOrWhiteSpace(NameTextBox.Text)
            || string.IsNullOrWhiteSpace(BaseUrlTextBox.Text)
            || string.IsNullOrWhiteSpace(ModelIdTextBox.Text))
        {
            AppMessageDialog.Show(this, "Provider Profile", "Provider, name, base URL, and model ID are required.", AppMessageDialogKind.Warning);
            return;
        }

        double? temperature = null;
        if (!string.IsNullOrWhiteSpace(TemperatureTextBox.Text)
            && double.TryParse(TemperatureTextBox.Text.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsedTemperature))
        {
            temperature = parsedTemperature;
        }

        int? maxOutputTokens = null;
        if (!string.IsNullOrWhiteSpace(MaxOutputTokensTextBox.Text)
            && int.TryParse(MaxOutputTokensTextBox.Text.Trim(), out var parsedMaxOutputTokens))
        {
            maxOutputTokens = parsedMaxOutputTokens;
        }

        Result = new ProviderProfileDialogResult(
            providerId.Trim(),
            NameTextBox.Text.Trim(),
            ModelIdTextBox.Text.Trim(),
            BaseUrlTextBox.Text.Trim(),
            temperature,
            maxOutputTokens);
        DialogResult = true;
    }

    private void Cancel_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void ProviderComboBox_OnSelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        var providerId = ProviderComboBox.SelectedValue?.ToString() ?? string.Empty;
        if (string.Equals(providerId, "gemini", StringComparison.OrdinalIgnoreCase)
            && (string.IsNullOrWhiteSpace(BaseUrlTextBox.Text) || string.Equals(BaseUrlTextBox.Text.Trim(), OpenAiBaseUrl, StringComparison.OrdinalIgnoreCase)))
        {
            BaseUrlTextBox.Text = GeminiBaseUrl;
            if (string.Equals(NameTextBox.Text.Trim(), "OpenAI", StringComparison.OrdinalIgnoreCase))
            {
                NameTextBox.Text = "Gemini";
            }
        }
        else if (string.Equals(providerId, "baidu", StringComparison.OrdinalIgnoreCase)
            && (string.IsNullOrWhiteSpace(BaseUrlTextBox.Text) || string.Equals(BaseUrlTextBox.Text.Trim(), OpenAiBaseUrl, StringComparison.OrdinalIgnoreCase)))
        {
            BaseUrlTextBox.Text = BaiduBaseUrl;
            ModelIdTextBox.Text = string.IsNullOrWhiteSpace(ModelIdTextBox.Text) ? "general" : ModelIdTextBox.Text;
            if (string.Equals(NameTextBox.Text.Trim(), "OpenAI", StringComparison.OrdinalIgnoreCase))
            {
                NameTextBox.Text = "Baidu Translate";
            }
        }
        else if (string.Equals(providerId, "openai", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(BaseUrlTextBox.Text))
        {
            BaseUrlTextBox.Text = OpenAiBaseUrl;
        }
    }
}
