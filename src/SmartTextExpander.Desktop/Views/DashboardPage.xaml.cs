using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Views;

public partial class DashboardPage : UserControl
{
    public DashboardPage()
    {
        InitializeComponent();
        Loaded += (_, _) => { Svc.Engine.EnabledChanged += OnEngine; Load(); };
        Unloaded += (_, _) => Svc.Engine.EnabledChanged -= OnEngine;
    }

    private void OnEngine(bool _) => Dispatcher.BeginInvoke(Load);

    private void Load()
    {
        var o = Svc.Stats.GetOverview();
        TotalText.Text = o.Total.ToString(); EnabledText.Text = o.Enabled.ToString();
        GroupsText.Text = o.Groups.ToString(); UsesText.Text = o.Uses.ToString();
        var on = Svc.Engine.IsEnabled;
        EngineText.Text = on ? "يعمل" : "متوقف";
        EngineText.Foreground = (System.Windows.Media.Brush)FindResource(on ? "SteSuccess" : "SteDanger");
        StartupText.Text = StartupService.IsEnabled() ? "مفعّل" : "غير مفعّل";
        ToggleButton.Content = on ? "إيقاف المحرك" : "تشغيل المحرك";

        TopPanel.Children.Clear();
        var top = Svc.Stats.Top(5);
        if (top.Count == 0)
        {
            TopPanel.Children.Add(new TextBlock { Text = "لا توجد بيانات استخدام بعد. ستظهر هنا بعد أن تبدأ باستخدام الاختصارات.", Style = (Style)FindResource("MutedText") });
            return;
        }
        var max = top.Max(t => t.Count);
        foreach (var t in top)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var name = new StackPanel();
            name.Children.Add(new TextBlock { Text = t.Name, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            name.Children.Add(new TextBlock { Text = t.Abbreviation, Style = (Style)FindResource("MutedText"), FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = HorizontalAlignment.Right });
            var bar = new ProgressBar { Minimum = 0, Maximum = max, Value = t.Count, Height = 8, Margin = new Thickness(10, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
            var cnt = new TextBlock { Text = t.Count.ToString(), FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(bar, 1); Grid.SetColumn(cnt, 2);
            g.Children.Add(name); g.Children.Add(bar); g.Children.Add(cnt);
            TopPanel.Children.Add(g);
        }
    }

    private void Add_Click(object s, RoutedEventArgs e) { App.MainWin?.OpenEditor(); Load(); }
    private void Search_Click(object s, RoutedEventArgs e) => App.MainWin?.Navigate("snippets", "");
    private void All_Click(object s, RoutedEventArgs e) => App.MainWin?.Navigate("snippets");
    private void Toggle_Click(object s, RoutedEventArgs e) => Svc.Engine.IsEnabled = !Svc.Engine.IsEnabled;
}
