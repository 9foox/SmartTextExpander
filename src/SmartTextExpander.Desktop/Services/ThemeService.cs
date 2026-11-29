using System;
using System.Linq;
using System.Windows;

namespace SmartTextExpander.Desktop.Services;

public static class ThemeService
{
    public static void Apply(string theme)
    {
        var dark = string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase);
        var app = Application.Current;
        if (app == null) return;

        // Keep WPF's Fluent control theme in sync with the application's palette.
        app.ThemeMode = dark ? ThemeMode.Dark : ThemeMode.Light;

        var palette = new ResourceDictionary
        {
            Source = new Uri(
                $"pack://application:,,,/SmartTextExpander;component/Themes/{(dark ? "Dark" : "Light")}.xaml",
                UriKind.Absolute)
        };

        var merged = app.Resources.MergedDictionaries;

        // Remove any previously applied palette, then insert the selected palette
        // before shared styles so DynamicResource references resolve immediately.
        for (var i = merged.Count - 1; i >= 0; i--)
        {
            var source = merged[i].Source?.OriginalString ?? string.Empty;
            if (source.Contains("/Themes/Light.xaml", StringComparison.OrdinalIgnoreCase) ||
                source.Contains("/Themes/Dark.xaml", StringComparison.OrdinalIgnoreCase))
            {
                merged.RemoveAt(i);
            }
        }

        merged.Insert(0, palette);
    }
}
