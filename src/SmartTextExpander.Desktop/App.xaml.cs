using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using SmartTextExpander.Core.Data;
using SmartTextExpander.Desktop.Dialogs;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop;

public partial class App : Application
{
    public static bool IsExiting;
    public static MainWindow? MainWin;
    public static QuickPopupWindow? Quick;
    public static TrayService? Tray;
    public static HotkeyManager? Hotkeys;

    private Mutex? _mutex;
    private EventWaitHandle? _showEvent;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _mutex = new Mutex(true, "SmartTextExpander.SingleInstance", out bool first);
        if (!first)
        {   // already running: ask it to show its window, then quit
            try { EventWaitHandle.OpenExisting("SmartTextExpander.ShowEvent").Set(); } catch { }
            Shutdown(); return;
        }
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "SmartTextExpander.ShowEvent");
        new Thread(() => { while (_showEvent.WaitOne()) { if (IsExiting) break; Dispatcher.BeginInvoke(ShowMain); } })
        { IsBackground = true }.Start();

        DispatcherUnhandledException += (_, a) => { Log(a.Exception); a.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, a) => Log(a.ExceptionObject as Exception);

        try { Svc.Init(); }
        catch (Exception ex)
        {
            UiHelper.Error("تعذر فتح قاعدة البيانات:\n" + ex.Message);
            IsExiting = true; Shutdown(); return;
        }

        ThemeService.Apply(Svc.Settings.Theme);
        bool hidden = e.Args.Contains("--background") || Svc.Settings.RunInBackground;

        Svc.Engine.PromptProvider = (snippet, vars) => Dispatcher.Invoke(() =>
        {
            var w = new VariablePromptWindow(snippet.Name, vars);
            return w.ShowDialog() == true ? w.Values : null;
        });
        Svc.Engine.Error += Log;
        Svc.Engine.Expanded += s =>
        {
            if (Svc.Settings.ShowNotification)
                Dispatcher.BeginInvoke(() => Tray?.Balloon("تم استبدال الاختصار", s.Abbreviation));
        };
        Svc.Engine.EnabledChanged += on => Dispatcher.BeginInvoke(() => Tray?.SetEngineState(on));
        try { Svc.Engine.Start(); }
        catch (Exception ex) { UiHelper.Error("تعذر تشغيل محرك الاستبدال:\n" + ex.Message); }

        System.Threading.Tasks.Task.Run(() =>
        {
            try { if (Svc.Settings.AutoBackup) Svc.Backup.AutoBackupIfDue(Svc.Settings.BackupDir); } catch (Exception ex) { Log(ex); }
        });

        Quick = new QuickPopupWindow();
        MainWin = new MainWindow();
        Tray = new TrayService(ShowMain, OpenQuick, on => Svc.Engine.IsEnabled = on, () => Svc.Engine.IsEnabled, ExitApp);

        Hotkeys = new HotkeyManager();
        Hotkeys.Pressed += OpenQuick;
        if (!Hotkeys.Register(Svc.Settings.QuickHotkey))
            Tray.Balloon("تعذر تسجيل الاختصار السريع", $"{Svc.Settings.QuickHotkey} مستخدم من برنامج آخر. غيّره من الإعدادات.");

        if (hidden) return;
        if (Svc.Settings.ShowSplash)
        {
            var splash = new SplashWindow();
            splash.Show();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
            t.Tick += (_, _) => { t.Stop(); ShowMain(); splash.Close(); };
            t.Start();
        }
        else ShowMain();
    }

    public static void ShowMain()
    {
        if (MainWin == null) return;
        if (!MainWin.IsVisible) MainWin.Show();
        if (MainWin.WindowState == WindowState.Minimized) MainWin.WindowState = WindowState.Normal;
        MainWin.Activate();
    }

    public static void OpenQuick() => Quick?.ShowFor(Win.GetForegroundWindow());

    public static void ExitApp()
    {
        IsExiting = true;
        try { Hotkeys?.Dispose(); Tray?.Dispose(); Svc.Engine?.Dispose(); } catch { }
        Current.Shutdown();
    }

    private static void Log(Exception? ex)
    {
        if (ex == null) return;
        try { File.AppendAllText(Path.Combine(AppPaths.DataDir, "error.log"), $"[{DateTime.Now:s}] {ex}\n\n"); } catch { }
    }
}
