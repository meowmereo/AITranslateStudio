using AITranslateStudio.Core.Projects;
using System.Windows;

namespace AITranslateStudio.App.Dialogs;

public partial class ProjectPropertiesDialog : Window
{
    private readonly ProjectMetadata _originalMetadata;

    public ProjectPropertiesDialog(ProjectMetadata metadata)
    {
        InitializeComponent();
        _originalMetadata = metadata;
        Metadata = metadata;

        TitleTextBox.Text = metadata.Title;
        AuthorTextBox.Text = metadata.Author;
        TranslatorTextBox.Text = metadata.Translator;
        SourceLanguageTextBox.Text = metadata.SourceLanguage;
        TargetLanguageTextBox.Text = metadata.TargetLanguage;
        DescriptionTextBox.Text = metadata.Description;
        TitleTextBox.Focus();
    }

    public ProjectMetadata Metadata { get; private set; }

    private void Cancel_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void Save_OnClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
        {
            AppMessageDialog.Show(this, "Project Properties", "Project title is required.", AppMessageDialogKind.Warning);
            return;
        }

        Metadata = _originalMetadata with
        {
            Title = TitleTextBox.Text.Trim(),
            Author = NormalizeOptional(AuthorTextBox.Text, "Unknown"),
            Translator = NormalizeOptional(TranslatorTextBox.Text),
            SourceLanguage = NormalizeOptional(SourceLanguageTextBox.Text, "zh-CN"),
            TargetLanguage = NormalizeOptional(TargetLanguageTextBox.Text, "vi-VN"),
            Description = NormalizeOptional(DescriptionTextBox.Text)
        };

        DialogResult = true;
    }

    private static string NormalizeOptional(string? value, string fallback = "")
    {
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
