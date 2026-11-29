using System.Windows;

namespace SmartTextExpander.Desktop.Services;

public static class UiHelper
{
    private const MessageBoxOptions Rtl = MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign;
    public static bool Confirm(string msg) =>
        MessageBox.Show(msg, "Smart Text Expander", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No, Rtl) == MessageBoxResult.Yes;
    public static void Error(string msg) =>
        MessageBox.Show(msg, "Smart Text Expander", MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK, Rtl);
    public static void Info(string msg) =>
        MessageBox.Show(msg, "Smart Text Expander", MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK, Rtl);

    /// <summary>Icon keys stored in the database -> Segoe MDL2 glyphs.</summary>
    public static readonly (string Key, string Glyph)[] Icons =
    {
        ("folder", "\uE8B7"), ("chat", "\uE8BD"), ("people", "\uE716"), ("mail", "\uE715"), ("star", "\uE734"),
        ("flag", "\uE7C1"), ("home", "\uE80F"), ("briefcase", "\uE821"), ("edit", "\uE70F"), ("warning", "\uE7BA")
    };
    public static string Glyph(string key)
    {
        foreach (var i in Icons) if (i.Key == key) return i.Glyph;
        return Icons[0].Glyph;
    }
    public static readonly string[] Colors = { "#2F6FED", "#1F9D61", "#E08A00", "#D64545", "#8E44AD", "#16A2B8", "#E84393", "#6C7A89" };
}
