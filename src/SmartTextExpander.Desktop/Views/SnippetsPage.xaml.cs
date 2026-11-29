using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartTextExpander.Core.Models;
using SmartTextExpander.Desktop.Dialogs;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Views;

public sealed class SnippetRow
{
    public Snippet S { get; init; } = null!;
    public string GroupName { get; init; } = "";
    public string Name => S.Name;
    public string Abbreviation => S.Abbreviation;
    public bool IsEnabled => S.IsEnabled;
    public int UseCount => S.UseCount;
    public string FavGlyph => S.IsFavorite ? "\uE735" : "\uE734";
    public string CreatedText => S.CreatedAt.ToLocalTime().ToString("yyyy/MM/dd");
    public string Preview
    {
        get { var t = S.Content.Replace("\r", "").Replace("\n", " ↵ "); return t.Length > 80 ? t[..80] + "…" : t; }
    }
}

public partial class SnippetsPage : UserControl
{
    private sealed record GroupFilterItem(long Id, string Name);
    private readonly bool _favoritesOnly;
    private readonly string? _initialSearch;
    private List<SnippetRow> _rows = new();
    private List<Group> _groups = new();
    private bool _loading;

    public SnippetsPage(bool favoritesOnly = false, string? search = null)
    {
        InitializeComponent();
        _favoritesOnly = favoritesOnly; _initialSearch = search;
        TitleText.Text = favoritesOnly ? "المفضلة" : "جميع الاختصارات";
        Loaded += (_, _) =>
        {
            Svc.Snippets.Changed += OnChanged; Svc.Groups.Changed += OnChanged;
            if (!string.IsNullOrEmpty(_initialSearch)) SearchBox.Text = _initialSearch;
            Load();
            SearchBox.Focus();
        };
        Unloaded += (_, _) => { Svc.Snippets.Changed -= OnChanged; Svc.Groups.Changed -= OnChanged; };
    }

    private void OnChanged() => Dispatcher.BeginInvoke(Load);

    private void Load()
    {
        _loading = true;
        var sel = GroupFilter.SelectedValue is long l ? l : -1;
        _groups = Svc.Groups.GetAll();
        var items = new List<GroupFilterItem> { new(-1, "كل المجموعات"), new(0, "بدون مجموعة") };
        items.AddRange(_groups.Select(g => new GroupFilterItem(g.Id, g.Name)));
        GroupFilter.ItemsSource = items;
        GroupFilter.SelectedValue = items.Any(i => i.Id == sel) ? sel : -1L;
        _rows = Svc.Snippets.GetAll().Select(s => new SnippetRow
        { S = s, GroupName = _groups.FirstOrDefault(g => g.Id == s.GroupId)?.Name ?? "—" }).ToList();
        _loading = false;
        Apply();
    }

    private void Filter_Changed(object sender, RoutedEventArgs e) { if (!_loading && IsLoaded) Apply(); }

    private void Apply()
    {
        IEnumerable<SnippetRow> q = _rows;
        if (_favoritesOnly) q = q.Where(r => r.S.IsFavorite);
        if (GroupFilter.SelectedValue is long g && g != -1) q = q.Where(r => (r.S.GroupId ?? 0) == g);
        var t = SearchBox.Text.Trim();
        if (t.Length > 0)
            q = q.Where(r => r.S.Name.Contains(t, StringComparison.OrdinalIgnoreCase) || r.S.Abbreviation.Contains(t, StringComparison.OrdinalIgnoreCase)
                || r.S.Content.Contains(t, StringComparison.OrdinalIgnoreCase) || r.S.Description.Contains(t, StringComparison.OrdinalIgnoreCase));
        q = SortBox.SelectedIndex switch
        {
            1 => q.OrderByDescending(r => r.S.UseCount).ThenBy(r => r.S.Name),
            2 => q.OrderByDescending(r => r.S.CreatedAt),
            3 => q.OrderByDescending(r => r.S.LastUsedAt ?? DateTime.MinValue),
            _ => q.OrderBy(r => r.S.Name)
        };
        var list = q.ToList();
        Rows.ItemsSource = list;
        CountText.Text = $"{list.Count} من {_rows.Count} اختصار";
        EmptyText.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = _rows.Count == 0 ? "لا توجد اختصارات بعد. اضغط «إضافة» لإنشاء أول اختصار." :
            _favoritesOnly && _rows.All(r => !r.S.IsFavorite) ? "لا توجد اختصارات مفضلة بعد." : "لا توجد نتائج مطابقة.";
    }

    private SnippetRow? Selected => Rows.SelectedItem as SnippetRow;
    private static SnippetRow? RowOf(object sender) => (sender as FrameworkElement)?.DataContext as SnippetRow;
    private void Edit(Snippet s) => new SnippetEditorWindow(s) { Owner = Window.GetWindow(this) }.ShowDialog();

    private void Add_Click(object sender, RoutedEventArgs e) =>
        new SnippetEditorWindow(null, GroupFilter.SelectedValue is long g && g > 0 ? g : null) { Owner = Window.GetWindow(this) }.ShowDialog();

    private void Grid_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject d && ItemsControl.ContainerFromElement(Rows, d) is DataGridRow && Selected != null) Edit(Selected.S);
    }

    private void Grid_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && Selected != null) { Delete_Click(sender, e); e.Handled = true; }
    }

    private void Edit_Click(object sender, RoutedEventArgs e) { if (Selected != null) Edit(Selected.S); }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var r = Selected; if (r == null) return;
        if (UiHelper.Confirm($"هل تريد حذف الاختصار «{r.Name}» ({r.Abbreviation})؟")) Svc.Snippets.Delete(r.S.Id);
    }

    private void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        var r = Selected; if (r == null) return;
        var existing = Svc.Snippets.GetAll().Select(s => s.Abbreviation).ToHashSet(StringComparer.OrdinalIgnoreCase);
        string abbr = r.S.Abbreviation + "_2"; int n = 2;
        while (existing.Contains(abbr)) abbr = r.S.Abbreviation + "_" + (++n);
        try
        {
            Svc.Snippets.Add(new Snippet { Name = r.S.Name + " (نسخة)", Abbreviation = abbr, Content = r.S.Content, Description = r.S.Description,
                GroupId = r.S.GroupId, IsEnabled = r.S.IsEnabled, AutoExpand = r.S.AutoExpand });
        }
        catch (Exception ex) { UiHelper.Error(ex.Message); }
    }

    private void CopyText_Click(object sender, RoutedEventArgs e)
    {
        if (Selected == null) return;
        try { Clipboard.SetText(Selected.S.Content); } catch (Exception ex) { UiHelper.Error("تعذر النسخ: " + ex.Message); }
    }

    private void Fav_Click(object sender, RoutedEventArgs e)
    {
        var r = RowOf(sender); if (r == null) return;
        r.S.IsFavorite = !r.S.IsFavorite;
        try { Svc.Snippets.Update(r.S); } catch (Exception ex) { r.S.IsFavorite = !r.S.IsFavorite; UiHelper.Error(ex.Message); }
    }

    private void Enabled_Click(object sender, RoutedEventArgs e)
    {
        var r = RowOf(sender); if (r == null) return;
        r.S.IsEnabled = ((CheckBox)sender).IsChecked == true;
        try { Svc.Snippets.Update(r.S); } catch (Exception ex) { UiHelper.Error(ex.Message); }
    }

    private void Menu_Opening(object sender, ContextMenuEventArgs e)
    {
        if (Selected == null) { e.Handled = true; return; }
        MoveMenu.Items.Clear();
        var none = new MenuItem { Header = "— بدون مجموعة —" };
        none.Click += (_, _) => Move(null);
        MoveMenu.Items.Add(none);
        foreach (var g in _groups)
        {
            var mi = new MenuItem { Header = g.Name };
            var id = g.Id;
            mi.Click += (_, _) => Move(id);
            MoveMenu.Items.Add(mi);
        }
    }

    private void Move(long? groupId)
    {
        var r = Selected; if (r == null) return;
        r.S.GroupId = groupId;
        try { Svc.Snippets.Update(r.S); } catch (Exception ex) { UiHelper.Error(ex.Message); }
    }
}
