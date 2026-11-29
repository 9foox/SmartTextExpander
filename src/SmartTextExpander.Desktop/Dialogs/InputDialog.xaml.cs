using System;
using System.Windows;

namespace SmartTextExpander.Desktop.Dialogs;

public partial class InputDialog : Window
{
    private readonly Func<string, string?>? _validate;
    public string Value => Box.Text.Trim();

    public InputDialog(string title, string prompt, string initial = "", Func<string, string?>? validate = null)
    {
        InitializeComponent();
        Title = title; PromptText.Text = prompt; Box.Text = initial; _validate = validate;
        Loaded += (_, _) => { Box.Focus(); Box.SelectAll(); };
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        var err = _validate?.Invoke(Value);
        if (err != null) { ErrorText.Text = err; return; }
        DialogResult = true;
    }
}
