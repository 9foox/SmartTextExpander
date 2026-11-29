using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartTextExpander.Core.Data;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Views;

public partial class UsagePage : UserControl
{
    public UsagePage() { InitializeComponent(); Loaded += (_, _) => Load(); }

    private void Load()
    {
        StatsCheck.IsChecked = Svc.Settings.StatsEnabled;
        UsesText.Text = Svc.Stats.GetOverview().Uses.ToString();
        var ts = Svc.Stats.TimeSaved();
        SavedText.Text = ts.TotalMinutes < 1 ? "أقل من دقيقة" : ts.TotalHours >= 1 ? $"{(int)ts.TotalHours} س {ts.Minutes} د" : $"{ts.Minutes} د";
        Chart(DailyChart, Svc.Stats.Daily(14), 14);
        Chart(MonthlyChart, Svc.Stats.Monthly(6), 6);

        FillList(TopPanel, Svc.Stats.Top(10).Select(t => (t.Name + "  " + t.Abbreviation, t.Count + " مرة")), "لا توجد بيانات بعد.");
        FillList(RecentPanel, Svc.Stats.Recent(10).Select(r => (r.Name + "  " + r.Abbreviation, r.AtLocal.ToString("yyyy/MM/dd HH:mm"))), "لا يوجد سجل استخدام بعد.");
    }

    private void FillList(StackPanel p, IEnumerable<(string Left, string Right)> items, string empty)
    {
        p.Children.Clear();
        var list = items.ToList();
        if (list.Count == 0) { p.Children.Add(new TextBlock { Text = empty, Style = (Style)FindResource("MutedText") }); return; }
        foreach (var (l, r) in list)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(new TextBlock { Text = l, TextTrimming = TextTrimming.CharacterEllipsis });
            var rt = new TextBlock { Text = r, Style = (Style)FindResource("MutedText"), Margin = new Thickness(12, 0, 0, 0) };
            Grid.SetColumn(rt, 1); g.Children.Add(rt);
            p.Children.Add(g);
        }
    }

    private void Chart(StackPanel host, List<Bucket> data, int n)
    {
        host.Children.Clear();
        var max = System.Math.Max(1, data.Max(d => d.Count));
        double w = (host.ActualWidth > 0 ? host.ActualWidth : 380) / n;
        foreach (var d in data)
        {
            var col = new Grid { Width = System.Math.Max(18, w - 4), Margin = new Thickness(2, 0, 2, 0) };
            col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            col.RowDefinitions.Add(new RowDefinition());
            col.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var cnt = new TextBlock { Text = d.Count > 0 ? d.Count.ToString() : "", FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center };
            var bar = new Border { Height = System.Math.Max(2, 110.0 * d.Count / max), VerticalAlignment = VerticalAlignment.Bottom,
                CornerRadius = new CornerRadius(3), Background = (Brush)FindResource("SteAccent"), Opacity = d.Count > 0 ? 1 : 0.25, Margin = new Thickness(2, 0, 2, 0) };
            var lbl = new TextBlock { Text = d.Label, FontSize = 9, HorizontalAlignment = HorizontalAlignment.Center, Foreground = (Brush)FindResource("SteMuted") };
            Grid.SetRow(cnt, 0); Grid.SetRow(bar, 1); Grid.SetRow(lbl, 2);
            col.Children.Add(cnt); col.Children.Add(bar); col.Children.Add(lbl);
            host.Children.Add(col);
        }
    }

    private void Stats_Click(object sender, RoutedEventArgs e) => Svc.Settings.StatsEnabled = StatsCheck.IsChecked == true;

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (!UiHelper.Confirm("سيتم مسح سجل الاستخدام وعدّادات الاستخدام لجميع الاختصارات. الاختصارات نفسها لن تُحذف. متابعة؟")) return;
        Svc.Stats.Clear();
        Svc.Snippets.NotifyChanged();
        Load();
    }
}
