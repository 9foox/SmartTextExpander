using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SmartTextExpander.Core.Matching;

namespace SmartTextExpander.Desktop.Dialogs;

public partial class VariablePromptWindow : Window
{
    private readonly List<(string Name, TextBox Box)> _boxes = new();
    public Dictionary<string, string> Values { get; } = new();

    public VariablePromptWindow(string snippetName, IReadOnlyList<string> variables)
    {
        InitializeComponent();
        Heading.Text = snippetName;
        foreach (var v in variables)
        {
            Fields.Children.Add(new TextBlock { Text = VariableProcessor.DisplayName(v), Margin = new Thickness(0, 6, 0, 3) });
            var tb = new TextBox { Padding = new Thickness(8, 6, 8, 6) };
            _boxes.Add((v, tb));
            Fields.Children.Add(tb);
        }
        Loaded += (_, _) => { Activate(); _boxes.FirstOrDefault().Box?.Focus(); };
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        foreach (var (name, box) in _boxes) Values[name] = box.Text;
        DialogResult = true;
    }
}
