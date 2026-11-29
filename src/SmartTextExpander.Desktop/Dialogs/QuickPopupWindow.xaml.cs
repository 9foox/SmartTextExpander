using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartTextExpander.Core.Matching;
using SmartTextExpander.Core.Models;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Dialogs;

public partial class QuickPopupWindow : Window
{
    private List<Snippet> _all = new();
    private IntPtr _target;

    public QuickPopupWindow() { InitializeComponent(); }

    /// <param name="target">The window that had focus when the hotkey was pressed; the text goes there.</param>
    public void ShowFor(IntPtr target)
    {
        _target = target;
        _all = Svc.Snippets.GetAll().Where(s => s.IsEnabled)
            .OrderByDescending(s => s.IsFavorite).ThenByDescending(s => s.UseCount).ThenBy(s => s.Name).ToList();
        SearchBox.Text = "";
        Filter();
        if (!IsVisible) Show();
        Activate();
        SearchBox.Focus();
        Keyboard.Focus(SearchBox);
    }

    private void Filter()
    {
        var q = SearchBox.Text.Trim();
        ResultList.ItemsSource = (q.Length == 0 ? _all : _all.Where(s =>
            s.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || s.Abbreviation.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            s.Content.Contains(q, StringComparison.OrdinalIgnoreCase) || s.Description.Contains(q, StringComparison.OrdinalIgnoreCase))).ToList();
        if (ResultList.Items.Count > 0) ResultList.SelectedIndex = 0; else PreviewText.Text = _all.Count == 0 ? "لا توجد اختصارات بعد." : "لا نتائج.";
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e) => Filter();

    private void List_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ResultList.SelectedItem is not Snippet s) return;
        var vars = VariableProcessor.GetPromptVariables(s.Content);
        PreviewText.Text = VariableProcessor.Resolve(s.Content, vars.ToDictionary(v => v, v => "«" + VariableProcessor.DisplayName(v) + "»"));
        ResultList.ScrollIntoView(s);
    }

    private void InsertSelected()
    {
        if (ResultList.SelectedItem is not Snippet s) return;
        Hide();
        Svc.Engine.InsertSnippet(s, _target);
    }

    private void List_DoubleClick(object sender, MouseButtonEventArgs e) => InsertSelected();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape: Hide(); e.Handled = true; break;
            case Key.Enter: InsertSelected(); e.Handled = true; break;
            case Key.Down: Move(1); e.Handled = true; break;
            case Key.Up: Move(-1); e.Handled = true; break;
        }
    }

    private void Move(int d)
    {
        if (ResultList.Items.Count == 0) return;
        ResultList.SelectedIndex = Math.Clamp(ResultList.SelectedIndex + d, 0, ResultList.Items.Count - 1);
    }

    private void Window_Deactivated(object? sender, EventArgs e) { if (IsVisible) Hide(); }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!App.IsExiting) { e.Cancel = true; Hide(); }
    }
}
