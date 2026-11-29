using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartTextExpander.Core.Data;
using SmartTextExpander.Core.Models;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Views;

public partial class SettingsPage : UserControl
{
    private bool _loading;

    public SettingsPage() { InitializeComponent(); Loaded += (_, _) => Load(); }

    private void Load()
    {
        _loading = true;
        var s = Svc.Settings;
        StartWithWindows.IsChecked = StartupService.IsEnabled();
        RunInBackground.IsChecked = s.RunInBackground; MinimizeToTray.IsChecked = s.MinimizeToTray; ShowSplash.IsChecked = s.ShowSplash;
        EngineEnabled.IsChecked = s.EngineEnabled; ShowNotification.IsChecked = s.ShowNotification; KeepTerminator.IsChecked = s.KeepTerminator;
        StatsEnabled.IsChecked = s.StatsEnabled;
        TerminatorBox.SelectedItem = TerminatorBox.Items.Cast<ComboBoxItem>().First(i => (string)i.Tag == s.Terminators.ToString());
        HotkeyBox.Text = s.QuickHotkey;
        ThemeDark.IsChecked = s.Theme == "dark"; ThemeLight.IsChecked = s.Theme != "dark";
        DataPath.Text = AppPaths.DataDir + (AppPaths.IsPortable ? "   (وضع Portable)" : "");
        _loading = false;
    }

    private void Setting_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var s = Svc.Settings;
        try
        {
            StartupService.Set(StartWithWindows.IsChecked == true);
            s.StartWithWindows = StartWithWindows.IsChecked == true;
        }
        catch (Exception ex) { UiHelper.Error("تعذر تغيير التشغيل مع Windows: " + ex.Message); }
        s.RunInBackground = RunInBackground.IsChecked == true; s.MinimizeToTray = MinimizeToTray.IsChecked == true;
        s.ShowSplash = ShowSplash.IsChecked == true; s.EngineEnabled = EngineEnabled.IsChecked == true;
        s.ShowNotification = ShowNotification.IsChecked == true; s.KeepTerminator = KeepTerminator.IsChecked == true;
        s.StatsEnabled = StatsEnabled.IsChecked == true;
    }

    private void Terminator_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || TerminatorBox.SelectedItem is not ComboBoxItem i) return;
        Svc.Settings.Terminators = Enum.Parse<TerminatorMode>((string)i.Tag);
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        Svc.Settings.Theme = ThemeDark.IsChecked == true ? "dark" : "light";
        ThemeService.Apply(Svc.Settings.Theme);
    }

    private void Hotkey_Focus(object sender, KeyboardFocusChangedEventArgs e) =>
        HotkeyMsg.Text = "اضغط الآن على الاختصار الجديد…";

    private void Hotkey_KeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin or Key.None or Key.ImeProcessed or Key.DeadCharProcessed) return;
        var mods = Keyboard.Modifiers;
        if (!(mods.HasFlag(ModifierKeys.Control) || mods.HasFlag(ModifierKeys.Alt) || mods.HasFlag(ModifierKeys.Windows)))
        { HotkeyMsg.Text = "يلزم استخدام Ctrl أو Alt أو Win مع المفتاح."; return; }

        var combo = HotkeyManager.Format(mods, key);
        var old = Svc.Settings.QuickHotkey;
        if (App.Hotkeys != null && App.Hotkeys.Register(combo))
        {
            Svc.Settings.QuickHotkey = combo; HotkeyBox.Text = combo; HotkeyMsg.Text = "تم حفظ الاختصار الجديد.";
        }
        else
        {
            App.Hotkeys?.Register(old);
            HotkeyMsg.Text = $"تعذر استخدام {combo} (مستخدم من برنامج آخر أو غير صالح). بقي الاختصار {old}.";
        }
    }

    private void Backups_Click(object sender, RoutedEventArgs e) => App.MainWin?.Navigate("backup");

    private void OpenData_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(AppPaths.DataDir) { UseShellExecute = true }); }
        catch (Exception ex) { UiHelper.Error(ex.Message); }
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        if (!UiHelper.Confirm("سيتم إرجاع جميع الإعدادات إلى الوضع الافتراضي. الاختصارات والمجموعات والنسخ الاحتياطية لن تتأثر. متابعة؟")) return;
        try { StartupService.Set(false); } catch { }
        Svc.Settings.ResetToDefaults();
        ThemeService.Apply(Svc.Settings.Theme);
        App.Hotkeys?.Register(Svc.Settings.QuickHotkey);
        Load();
    }
}
