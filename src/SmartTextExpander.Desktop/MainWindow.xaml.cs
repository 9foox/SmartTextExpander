
using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartTextExpander.Desktop.Dialogs;
using SmartTextExpander.Desktop.Services;
using SmartTextExpander.Desktop.Views;

namespace SmartTextExpander.Desktop;

public partial class MainWindow : Window
{
    private bool _navigating;
    private bool _trayHintShown;
    private bool _uiReady;

    public MainWindow()
    {
        InitializeComponent();
        _uiReady = true;

        Svc.Engine.EnabledChanged += _ => Dispatcher.BeginInvoke(RefreshEngine);

        Loaded += (_, _) =>
        {
            RefreshEngine();

            if (Host.Content == null)
                Navigate("dashboard");
        };

        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized &&
                Svc.Settings.MinimizeToTray)
            {
                Hide();
            }
        };
    }

    private void RefreshEngine()
    {
        var on = Svc.Engine.IsEnabled;

        EngineLabel.Text = on
            ? "المحرك يعمل — اضغط للإيقاف"
            : "المحرك متوقف — اضغط للتشغيل";

        EngineDot.Fill = (Brush)FindResource(
            on ? "SteSuccess" : "SteDanger"
        );
    }

    private void Engine_Click(object sender, RoutedEventArgs e)
    {
        Svc.Engine.IsEnabled = !Svc.Engine.IsEnabled;
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!_uiReady || _navigating)
            return;

        if (sender is not FrameworkElement element)
            return;

        if (string.IsNullOrWhiteSpace(element.Uid))
            return;

        Navigate(element.Uid);
    }

    /// <summary>
    /// Opens a page and highlights its sidebar item.
    /// </summary>
    public void Navigate(string key, string? search = null)
    {
        if (string.IsNullOrWhiteSpace(key))
            key = "dashboard";

        _navigating = true;

        try
        {
            foreach (var rb in FindRadios(this))
                rb.IsChecked = rb.Uid == key;
        }
        finally
        {
            _navigating = false;
        }

        Host.Content = key switch
        {
            "snippets" => new SnippetsPage(false, search),
            "favorites" => new SnippetsPage(true, search),
            "groups" => new GroupsPage(),
            "usage" => new UsagePage(),
            "backup" => new BackupPage(),
            "settings" => new SettingsPage(),
            "about" => new AboutPage(),
            _ => new DashboardPage()
        };
    }

    private static System.Collections.Generic.IEnumerable<RadioButton> FindRadios(
        DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);

            if (child is RadioButton radioButton)
                yield return radioButton;

            foreach (var item in FindRadios(child))
                yield return item;
        }
    }

    private void AddSnippet_Click(object sender, RoutedEventArgs e)
    {
        OpenEditor();
    }

    public void OpenEditor()
    {
        new SnippetEditorWindow { Owner = this }.ShowDialog();
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        if (UiHelper.Confirm(
            "عند الخروج الكامل يتوقف محرك الاستبدال ولن تعمل الاختصارات. هل تريد الخروج؟"))
        {
            App.ExitApp();
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!App.IsExiting)
        {
            // Keep the engine running in the system tray.
            e.Cancel = true;
            Hide();

            if (!_trayHintShown)
            {
                _trayHintShown = true;

                App.Tray?.Balloon(
                    "Smart Text Expander",
                    "ما زال البرنامج يعمل في الخلفية. للخروج استخدم أيقونة الشريط."
                );
            }
        }

        base.OnClosing(e);
    }
}
