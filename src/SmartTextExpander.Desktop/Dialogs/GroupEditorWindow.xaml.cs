using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartTextExpander.Core.Models;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Dialogs;

public partial class GroupEditorWindow : Window
{
    private readonly Group _group;
    public Group Result => _group;

    public GroupEditorWindow(Group? existing = null)
    {
        InitializeComponent();
        _group = existing == null ? new Group { Color = UiHelper.Colors[0], Icon = "folder" }
            : new Group { Id = existing.Id, Name = existing.Name, Color = existing.Color, Icon = existing.Icon };
        NameBox.Text = _group.Name;

        foreach (var c in UiHelper.Colors)
        {
            var rb = new RadioButton { GroupName = "color", Tag = c, Margin = new Thickness(0, 0, 8, 0), IsChecked = c == _group.Color,
                Content = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13),
                    Background = (Brush)new BrushConverter().ConvertFromString(c)! } };
            ColorPanel.Children.Add(rb);
        }
        foreach (var (key, glyph) in UiHelper.Icons)
        {
            var rb = new RadioButton { GroupName = "icon", Tag = key, Margin = new Thickness(0, 0, 8, 0), IsChecked = key == _group.Icon,
                Content = new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 18 } };
            IconPanel.Children.Add(rb);
        }
        Loaded += (_, _) => NameBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text)) { ErrorText.Text = "اسم المجموعة مطلوب."; return; }
        _group.Name = NameBox.Text.Trim();
        foreach (RadioButton rb in ColorPanel.Children) if (rb.IsChecked == true) _group.Color = (string)rb.Tag;
        foreach (RadioButton rb in IconPanel.Children) if (rb.IsChecked == true) _group.Icon = (string)rb.Tag;
        DialogResult = true;
    }
}
