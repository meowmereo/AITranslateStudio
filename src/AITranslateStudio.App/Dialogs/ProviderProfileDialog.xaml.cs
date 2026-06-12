using AITranslateStudio.App.Services;
using AITranslateStudio.Core.Providers;
using System.Windows;

namespace AITranslateStudio.App.Dialogs;

public partial class ProviderProfileDialog : Window
{
    private readonly IReadOnlyList<ProviderCatalog> _catalogs;
    private readonly Guid? _profileId;
    private readonly bool _isEditMode;
    private bool _isInitializing;

    public ProviderProfileDialog(IReadOnlyList<ProviderCatalog> catalogs, ProviderProfileDialogResult initialValue)
    {
        InitializeComponent();
        _catalogs = catalogs.Where(catalog => !catalog.IsSimulation).ToList();
        _profileId = initialValue.ProfileId;
        _isEditMode = initialValue.ProfileId is not null;
        _isInitializing = true;
        TitleTextBlock.Text = _isEditMode ? "Provider Config" : "Create Provider Profile";
        DescriptionTextBlock.Text = _isEditMode
            ? "Edit the selected provider profile. Keys are managed separately."
            : "Create a provider profile. Add protected keys after saving.";
        ProviderComboBox.ItemsSource = _catalogs;
        ProviderComboBox.SelectionChanged += ProviderComboBox_OnSelectionChanged;
        ProfilePresetComboBox.SelectionChanged += ProfilePresetComboBox_OnSelectionChanged;
        ProviderComboBox.SelectedValue = initialValue.ProviderId;
        ProviderComboBox.IsEnabled = !_isEditMode;
        NameTextBox.Text = initialValue.Name;
        BaseUrlTextBox.Text = initialValue.BaseUrl;
        ModelIdTextBox.Text = initialValue.ModelId;
        TemperatureTextBox.Text = initialValue.Temperature?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        MaxOutputTokensTextBox.Text = initialValue.MaxOutputTokens?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        ApiKeyRequiredCheckBox.IsChecked = initialValue.ApiKeyRequired;

        if (ProviderComboBox.SelectedItem is null && ProviderComboBox.Items.Count > 0)
        {
            ProviderComboBox.SelectedIndex = 0;
        }

        RefreshPresetList(selectForBaseUrl: initialValue.BaseUrl);
        _isInitializing = false;
        if (!_isEditMode && string.IsNullOrWhiteSpace(initialValue.BaseUrl))
        {
            ApplySelectedProviderDefaults();
        }

        ApplyProviderForm();
    }

    public ProviderProfileDialogResult? Result { get; private set; }

    private void Save_OnClick(object sender, RoutedEventArgs e)
    {
        var providerId = ProviderComboBox.SelectedValue?.ToString() ?? string.Empty;
        var defaults = ProviderProfileDefaults.Resolve(providerId, _catalogs);
        var requiresModel = defaults.RequiresModel;
        if (string.IsNullOrWhiteSpace(providerId)
            || string.IsNullOrWhiteSpace(NameTextBox.Text)
            || string.IsNullOrWhiteSpace(BaseUrlTextBox.Text)
            || (requiresModel && string.IsNullOrWhiteSpace(ModelIdTextBox.Text)))
        {
            AppMessageDialog.Show(this, "Provider Profile", requiresModel
                ? "Provider, name, base URL, and model ID are required."
                : "Provider, name, and base URL are required.", AppMessageDialogKind.Warning);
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
            _profileId,
            providerId.Trim(),
            NameTextBox.Text.Trim(),
            requiresModel ? ModelIdTextBox.Text.Trim() : defaults.ModelId,
            BaseUrlTextBox.Text.Trim(),
            requiresModel ? temperature : null,
            requiresModel ? maxOutputTokens : null,
            ApiKeyRequiredCheckBox.IsChecked == true);
        DialogResult = true;
    }

    private void Cancel_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void ProviderComboBox_OnSelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!_isInitializing && !_isEditMode)
        {
            RefreshPresetList();
            ApplySelectedProviderDefaults();
        }
        else
        {
            RefreshPresetList();
        }

        ApplyProviderForm();
    }

    private void ProfilePresetComboBox_OnSelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isInitializing || _isEditMode || ProfilePresetComboBox.SelectedItem is not ProviderProfilePreset preset)
        {
            return;
        }

        ApplyPreset(preset);
    }

    private void ApplySelectedProviderDefaults()
    {
        var defaults = ProviderProfileDefaults.Resolve(ProviderComboBox.SelectedValue?.ToString() ?? string.Empty, _catalogs);
        NameTextBox.Text = defaults.DisplayName;
        BaseUrlTextBox.Text = defaults.BaseUrl;
        ModelIdTextBox.Text = defaults.ModelId;
        ApiKeyRequiredCheckBox.IsChecked = defaults.ApiKeyRequired;
        TemperatureTextBox.Text = string.Empty;
        MaxOutputTokensTextBox.Text = string.Empty;

        if (ProfilePresetComboBox.SelectedItem is ProviderProfilePreset preset)
        {
            ApplyPreset(preset, forceName: true);
        }
    }

    private void ApplyProviderForm()
    {
        var providerId = ProviderComboBox.SelectedValue?.ToString() ?? string.Empty;
        var defaults = ProviderProfileDefaults.Resolve(providerId, _catalogs);
        var requiresModel = defaults.RequiresModel;
        var presetsVisible = ProfilePresetComboBox.Items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        PresetLabel.Visibility = presetsVisible;
        ProfilePresetComboBox.Visibility = presetsVisible;
        ModelIdLabel.Visibility = requiresModel ? Visibility.Visible : Visibility.Collapsed;
        ModelIdTextBox.Visibility = requiresModel ? Visibility.Visible : Visibility.Collapsed;
        ApiKeyRequiredLabel.Visibility = requiresModel ? Visibility.Visible : Visibility.Collapsed;
        ApiKeyRequiredCheckBox.Visibility = requiresModel ? Visibility.Visible : Visibility.Collapsed;
        AdvancedBorder.Visibility = defaults.SupportsGenerationControls ? Visibility.Visible : Visibility.Collapsed;

        if (!requiresModel && string.IsNullOrWhiteSpace(ModelIdTextBox.Text))
        {
            ModelIdTextBox.Text = defaults.ModelId;
        }
    }

    private void RefreshPresetList(string? selectForBaseUrl = null)
    {
        var providerId = ProviderComboBox.SelectedValue?.ToString() ?? string.Empty;
        var presets = ProviderProfileDefaults.GetPresets(providerId);
        ProfilePresetComboBox.ItemsSource = presets;

        if (presets.Count == 0)
        {
            ProfilePresetComboBox.SelectedItem = null;
            return;
        }

        var baseUrl = string.IsNullOrWhiteSpace(selectForBaseUrl) ? BaseUrlTextBox.Text : selectForBaseUrl;
        var selectedPreset = presets.FirstOrDefault(preset =>
                !string.IsNullOrWhiteSpace(preset.BaseUrl)
                && string.Equals(NormalizeUrl(preset.BaseUrl), NormalizeUrl(baseUrl), StringComparison.OrdinalIgnoreCase))
            ?? presets[0];
        ProfilePresetComboBox.SelectedItem = selectedPreset;
    }

    private void ApplyPreset(ProviderProfilePreset preset, bool forceName = false)
    {
        if (forceName || string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            NameTextBox.Text = preset.DisplayName;
        }

        if (!string.IsNullOrWhiteSpace(preset.BaseUrl))
        {
            BaseUrlTextBox.Text = preset.BaseUrl;
        }

        if (!string.IsNullOrWhiteSpace(preset.ModelId))
        {
            ModelIdTextBox.Text = preset.ModelId;
        }

        ApiKeyRequiredCheckBox.IsChecked = preset.ApiKeyRequired;
    }

    private static string NormalizeUrl(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().TrimEnd('/');
    }
}
