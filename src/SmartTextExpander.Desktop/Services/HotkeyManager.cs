using System;
using System.Windows.Input;
using System.Windows.Interop;

namespace SmartTextExpander.Desktop.Services;

public sealed class HotkeyManager : IDisposable
{
    private const int WM_HOTKEY = 0x0312, Id = 0xB00B;
    private readonly HwndSource _src;
    private bool _registered;
    public event Action? Pressed;

    public HotkeyManager()
    {
        // message-only window (HWND_MESSAGE) that receives WM_HOTKEY
        _src = new HwndSource(new HwndSourceParameters("STE_HotkeyWindow") { ParentWindow = new IntPtr(-3), Width = 0, Height = 0 });
        _src.AddHook(Hook);
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == Id) { handled = true; Pressed?.Invoke(); }
        return IntPtr.Zero;
    }

    /// <summary>Format: "Ctrl+Alt+Shift+Win+Key" e.g. "Ctrl+Space". At least one modifier is required.</summary>
    public static bool TryParse(string combo, out uint mods, out uint vk)
    {
        mods = 0; vk = 0;
        foreach (var raw in combo.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "alt": mods |= 0x1; break;
                case "ctrl": case "control": mods |= 0x2; break;
                case "shift": mods |= 0x4; break;
                case "win": mods |= 0x8; break;
                default:
                    if (!Enum.TryParse<Key>(raw, true, out var key) || key == Key.None) return false;
                    vk = (uint)KeyInterop.VirtualKeyFromKey(key);
                    break;
            }
        }
        return vk != 0 && (mods & 0xB) != 0;
    }

    public static string Format(ModifierKeys m, Key k)
    {
        var parts = new System.Collections.Generic.List<string>();
        if (m.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (m.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (m.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (m.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        parts.Add(k.ToString());
        return string.Join("+", parts);
    }

    public bool Register(string combo)
    {
        Unregister();
        if (!TryParse(combo, out var mods, out var vk)) return false;
        _registered = Win.RegisterHotKey(_src.Handle, Id, mods | 0x4000 /*MOD_NOREPEAT*/, vk);
        return _registered;
    }

    public void Unregister()
    {
        if (_registered) { Win.UnregisterHotKey(_src.Handle, Id); _registered = false; }
    }

    public void Dispose() { Unregister(); _src.Dispose(); }
}
