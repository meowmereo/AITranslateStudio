using AITranslateStudio.Application.Projects;
using System.Windows;
using Forms = System.Windows.Forms;

namespace AITranslateStudio.App.Dialogs;

public partial class NewProjectDialog : Window
{
    public NewProjectDialog()
    {
        InitializeComponent();
        ParentDirectoryTextBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        TitleTextBox.Focus();
    }

    public CreateProjectRequest? Request { get; private set; }

    private void Browse_OnClick(object sender, RoutedEventArgs e)
    {
        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = "Select where the project folder should be created",
            UseDescriptionForTitle = true,
            SelectedPath = ParentDirectoryTextBox.Text
        };

        if (dialog.ShowDialog() == Forms.DialogResult.OK)
        {
            ParentDirectoryTextBox.Text = dialog.SelectedPath;
        }
    }

    private void Cancel_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void Create_OnClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
        {
            System.Windows.MessageBox.Show(this, "Project title is required.", "New Project", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(ParentDirectoryTextBox.Text))
        {
            System.Windows.MessageBox.Show(this, "Project location is required.", "New Project", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Request = new CreateProjectRequest
        {
            ParentDirectory = ParentDirectoryTextBox.Text,
            Title = TitleTextBox.Text,
            Author = AuthorTextBox.Text,
            Translator = TranslatorTextBox.Text,
            SourceLanguage = SourceLanguageTextBox.Text,
            TargetLanguage = TargetLanguageTextBox.Text,
            Description = DescriptionTextBox.Text
        };

        DialogResult = true;
    }
}
