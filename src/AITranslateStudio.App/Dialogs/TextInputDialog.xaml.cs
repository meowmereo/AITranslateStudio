using System.Windows;

namespace AITranslateStudio.App.Dialogs;

public partial class TextInputDialog : Window
{
    public TextInputDialog(string title, string label, string initialValue, bool isMultiline = false)
    {
        InitializeComponent();
        Title = title;
        TitleTextBlock.Text = title;
        LabelTextBlock.Text = label;
        ValueTextBox.Text = initialValue;
        if (isMultiline)
        {
            Width = 620;
            MinHeight = 360;
            ValueTextBox.MinHeight = 160;
            ValueTextBox.AcceptsReturn = true;
            ValueTextBox.TextWrapping = TextWrapping.Wrap;
            ValueTextBox.VerticalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Auto;
        }

        ValueTextBox.SelectAll();
        ValueTextBox.Focus();
    }

    public string Value => ValueTextBox.Text.Trim();

    private void Ok_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void Cancel_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
