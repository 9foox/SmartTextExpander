using System;
using Microsoft.Win32;

namespace SmartTextExpander.Desktop.Services;

/// <summary>Run-with-Windows via HKCU\...\Run (no admin rights needed, removed on uninstall by the installer).</summary>
public static class StartupService
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "SmartTextExpander";

    public static bool IsEnabled()
    {
        using var k = Registry.CurrentUser.OpenSubKey(KeyPath);
        return k?.GetValue(ValueName) is string;
    }

    public static void Set(bool enable)
    {
        using var k = Registry.CurrentUser.CreateSubKey(KeyPath);
        if (enable) k.SetValue(ValueName, $"\"{Environment.ProcessPath}\" --background");
        else k.DeleteValue(ValueName, false);
    }
}
