using System.Windows;
using static SmartTextExpander.Engine.NativeMethods;

namespace SmartTextExpander.Engine;

/// <summary>Sends backspaces and inserts text into the focused window. Must be called from an STA thread.</summary>
public static class TextInjector
{
    private static INPUT Key(ushort vk, bool up) => new()
    { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = up ? KEYEVENTF_KEYUP : 0 } } };

    private static INPUT Uni(char c, bool up) => new()
    { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wScan = c, dwFlags = KEYEVENTF_UNICODE | (up ? KEYEVENTF_KEYUP : 0) } } };

    private static void Send(List<INPUT> list) =>
        SendInput((uint)list.Count, list.ToArray(), System.Runtime.InteropServices.Marshal.SizeOf<INPUT>());

    public static void Backspaces(int count)
    {
        var l = new List<INPUT>();
        for (int i = 0; i < count; i++) { l.Add(Key(VK_BACK, false)); l.Add(Key(VK_BACK, true)); }
        if (l.Count > 0) Send(l);
    }

    /// <summary>Short single-line text goes as Unicode key events; anything else via clipboard (clipboard is restored).</summary>
    public static void InsertText(string text, int clipboardThreshold = 40)
    {
        if (text.Length <= clipboardThreshold && !text.Contains('\n') && !text.Contains('\r'))
        {
            var l = new List<INPUT>();
            foreach (var ch in text) { l.Add(Uni(ch, false)); l.Add(Uni(ch, true)); }
            Send(l);
            return;
        }
        PasteViaClipboard(text);
    }

    private static void PasteViaClipboard(string text)
    {
        IDataObject? backup = null;
        var saved = new Dictionary<string, object>();
        try
        {
            backup = Clipboard.GetDataObject();
            if (backup != null)
                foreach (var f in backup.GetFormats(false))
                {
                    try { var d = backup.GetData(f, false); if (d != null) saved[f] = d; } catch { }
                }
        }
        catch { }

        if (!SetClipboardRetry(text)) return;
        Send(new List<INPUT> { Key(VK_CONTROL, false), Key(VK_V, false), Key(VK_V, true), Key(VK_CONTROL, true) });
        Thread.Sleep(150); // let the target app read the clipboard before restoring it

        try
        {
            if (saved.Count > 0)
            {
                var restore = new DataObject();
                foreach (var kv in saved) restore.SetData(kv.Key, kv.Value);
                Clipboard.SetDataObject(restore, true);
            }
            else Clipboard.Clear();
        }
        catch { }
    }

    private static bool SetClipboardRetry(string text)
    {
        for (int i = 0; i < 10; i++)
        {
            try { Clipboard.SetDataObject(text, true); return true; }
            catch { Thread.Sleep(30); }
        }
        return false;
    }
}
