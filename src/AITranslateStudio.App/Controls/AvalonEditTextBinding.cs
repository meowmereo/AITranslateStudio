using ICSharpCode.AvalonEdit;
using System.Windows;

namespace AITranslateStudio.App.Controls;

public static class AvalonEditTextBinding
{
    public static readonly DependencyProperty BoundTextProperty =
        DependencyProperty.RegisterAttached(
            "BoundText",
            typeof(string),
            typeof(AvalonEditTextBinding),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnBoundTextChanged));

    public static string GetBoundText(DependencyObject obj)
    {
        return (string)obj.GetValue(BoundTextProperty);
    }

    public static void SetBoundText(DependencyObject obj, string value)
    {
        obj.SetValue(BoundTextProperty, value);
    }

    private static void OnBoundTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextEditor editor)
        {
            return;
        }

        editor.TextChanged -= OnTextChanged;
        var newText = e.NewValue as string ?? string.Empty;

        if (!string.Equals(editor.Text, newText, StringComparison.Ordinal))
        {
            editor.Text = newText;
        }

        editor.TextChanged += OnTextChanged;
    }

    private static void OnTextChanged(object? sender, EventArgs e)
    {
        if (sender is TextEditor editor)
        {
            SetBoundText(editor, editor.Text);
        }
    }
}
