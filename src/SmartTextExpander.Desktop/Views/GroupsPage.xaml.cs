using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartTextExpander.Core.Models;
using SmartTextExpander.Desktop.Dialogs;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Views;

public partial class GroupsPage : UserControl
{
    private sealed class GroupRow
    {
        public Group G { get; init; } = null!;
        public string Name => G.Name;
        public string Glyph => UiHelper.Glyph(G.Icon);
        public Brush Brush => (Brush)new BrushConverter().ConvertFromString(G.Color)!;
        public string CountText { get; init; } = "";
    }

    public GroupsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => { Svc.Groups.Changed += OnChanged; Svc.Snippets.Changed += OnChanged; Load(); };
        Unloaded += (_, _) => { Svc.Groups.Changed -= OnChanged; Svc.Snippets.Changed -= OnChanged; };
    }

    private void OnChanged() => Dispatcher.BeginInvoke(Load);

    private void Load()
    {
        var selected = (GroupList.SelectedItem as GroupRow)?.G.Id;
        var all = Svc.Snippets.GetAll();
        var rows = Svc.Groups.GetAll().Select(g => new GroupRow { G = g, CountText = all.Count(s => s.GroupId == g.Id) + " اختصار" }).ToList();
        GroupList.ItemsSource = rows;
        GroupList.SelectedItem = rows.FirstOrDefault(r => r.G.Id == selected) ?? rows.FirstOrDefault();
    }

    private void Group_Selected(object sender, SelectionChangedEventArgs e)
    {
        if (GroupList.SelectedItem is not GroupRow r) { Members.ItemsSource = null; return; }
        MembersTitle.Text = "اختصارات: " + r.Name;
        Members.ItemsSource = Svc.Snippets.GetAll().Where(s => s.GroupId == r.G.Id).ToList();
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new GroupEditorWindow { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() != true) return;
        try { Svc.Groups.Add(dlg.Result.Name, dlg.Result.Color, dlg.Result.Icon); }
        catch (Exception ex) { UiHelper.Error(ex.Message); }
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (GroupList.SelectedItem is not GroupRow r) return;
        var dlg = new GroupEditorWindow(r.G) { Owner = Window.GetWindow(this) };
        if (dlg.ShowDialog() != true) return;
        try { Svc.Groups.Update(dlg.Result); } catch (Exception ex) { UiHelper.Error(ex.Message); }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (GroupList.SelectedItem is not GroupRow r) return;
        var n = Svc.Groups.CountSnippets(r.G.Id);
        var msg = n == 0 ? $"حذف المجموعة «{r.Name}»؟" : $"حذف المجموعة «{r.Name}»؟ الاختصارات الـ {n} الموجودة فيها لن تُحذف وستصبح بلا مجموعة.";
        if (UiHelper.Confirm(msg)) Svc.Groups.Delete(r.G.Id);
    }
}
