using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using SmartTextExpander.Core.Data;
using SmartTextExpander.Core.Matching;
using SmartTextExpander.Core.Models;
using static SmartTextExpander.Engine.NativeMethods;

namespace SmartTextExpander.Engine;

public sealed class EngineOptions
{
    public bool StatsEnabled { get; set; } = true;
    /// <summary>Re-type the terminator (space/enter/...) after the expanded text.</summary>
    public bool KeepTerminator { get; set; } = true;
    public TerminatorMode Terminators { get; set; } = TerminatorMode.All;

    public bool IsTerminator(char c) => Terminators switch
    {
        TerminatorMode.SpaceOnly => c == ' ',
        TerminatorMode.SpaceEnterTab => c is ' ' or '\n' or '\t',
        _ => SnippetMatcher.IsTerminator(c)
    };
}

/// <summary>
/// Independent of any UI. Installs a low-level keyboard hook, tracks the current word in memory only,
/// and replaces a registered abbreviation with its text. Nothing typed is stored or sent anywhere.
/// </summary>
public sealed class ExpansionEngine : IDisposable
{
    private readonly SnippetRepository _repo;
    private readonly SnippetMatcher _matcher = new();
    private readonly LowLevelKeyboardProc _proc; // field keeps the delegate alive (prevents GC crash)
    private readonly BlockingCollection<Action> _jobs = new();
    private readonly Thread _worker;
    private IntPtr _hook;
    private IntPtr _lastWindow;
    private volatile bool _busy;
    private volatile bool _enabled = true;

    public EngineOptions Options { get; } = new();
    public event Action<Snippet>? Expanded;
    public event Action<Exception>? Error;
    public event Action<bool>? EnabledChanged;

    /// <summary>
    /// Asked for values of {custom} variables. Called on the engine worker thread; the host must show its
    /// own dialog (on the UI thread) and return the values, or null if the user cancelled.
    /// </summary>
    public Func<Snippet, IReadOnlyList<string>, Dictionary<string, string>?>? PromptProvider { get; set; }

    public bool IsEnabled
    {
        get => _enabled;
        set { if (_enabled == value) return; _enabled = value; _matcher.Reset(); EnabledChanged?.Invoke(value); }
    }

    public ExpansionEngine(SnippetRepository repo)
    {
        _repo = repo;
        _proc = HookCallback;
        _repo.Changed += Reload;
        Reload();
        _worker = new Thread(WorkerLoop) { IsBackground = true, Name = "STE-Injector" };
        _worker.SetApartmentState(ApartmentState.STA); // clipboard needs STA
        _worker.Start();
    }

    public void Reload()
    {
        try { _matcher.Rebuild(_repo.GetAll()); } catch (Exception ex) { Error?.Invoke(ex); }
    }

    public void Start()
    {
        if (_hook != IntPtr.Zero) return;
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }

    public void Stop()
    {
        if (_hook != IntPtr.Zero) { UnhookWindowsHookEx(_hook); _hook = IntPtr.Zero; }
    }

    /// <summary>Inserts a snippet chosen from the quick popup into the window that had focus before it.</summary>
    public void InsertSnippet(Snippet s, IntPtr targetWindow)
    {
        _busy = true;
        _jobs.Add(() =>
        {
            try
            {
                if (targetWindow != IntPtr.Zero) { SetForegroundWindow(targetWindow); Thread.Sleep(120); }
                var text = ResolveText(s, targetWindow);
                if (text == null) return;
                TextInjector.InsertText(text);
                _repo.RegisterUse(s.Id, text.Length, Options.StatsEnabled);
                Expanded?.Invoke(s);
            }
            catch (Exception ex) { Error?.Invoke(ex); }
            finally { Thread.Sleep(30); _matcher.Reset(); _busy = false; }
        });
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0 && _enabled && !_busy && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                if ((k.flags & LLKHF_INJECTED) == 0 && HandleKey(k)) return (IntPtr)1; // swallow terminator
            }
        }
        catch (Exception ex) { Error?.Invoke(ex); } // never let an exception escape the hook
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    /// <returns>true if the key was consumed because an expansion was triggered.</returns>
    private bool HandleKey(KBDLLHOOKSTRUCT k)
    {
        var fg = GetForegroundWindow();
        if (fg != _lastWindow) { _matcher.Reset(); _lastWindow = fg; }

        bool ctrl = (GetKeyState(VK_CONTROL) & 0x8000) != 0;
        bool alt = (GetKeyState(VK_MENU) & 0x8000) != 0;
        bool win = (GetKeyState(VK_LWIN) & 0x8000) != 0 || (GetKeyState(VK_RWIN) & 0x8000) != 0;
        if ((ctrl && !alt) || win) { _matcher.Reset(); return false; } // shortcuts (AltGr = Ctrl+Alt is allowed)

        switch ((ushort)k.vkCode)
        {
            case VK_SHIFT or VK_CONTROL or VK_MENU or VK_CAPITAL or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5: return false;
            case VK_BACK: _matcher.Backspace(); return false;
            case VK_ESCAPE: _matcher.Reset(); return false;
        }

        char? c = (ushort)k.vkCode switch
        {
            VK_RETURN => '\n',
            VK_TAB => '\t',
            _ => Translate(k, fg)
        };
        if (c == null) { _matcher.Reset(); return false; } // arrows, F-keys, Home/End...

        if (Options.IsTerminator(c.Value))
        {
            var m = _matcher.TryMatch();
            if (m != null)
            {
                _matcher.Reset();
                var term = c.Value;
                _busy = true;
                _jobs.Add(() => Expand(m, term, fg));
                return true;
            }
        }
        // Not an expansion: remember the character (including punctuation/space) so that
        // abbreviations that start with a symbol such as ';' or '/' and the "inside a word" check work.
        _matcher.Append(c.Value);
        return false;
    }

    private static char? Translate(KBDLLHOOKSTRUCT k, IntPtr fg)
    {
        var tid = GetWindowThreadProcessId(fg, out _);
        var hkl = GetKeyboardLayout(tid); // layout of the window being typed in (Arabic / English...)
        var state = new byte[256];
        if ((GetKeyState(VK_SHIFT) & 0x8000) != 0) state[VK_SHIFT] = 0x80;
        if ((GetKeyState(VK_CAPITAL) & 1) != 0) state[VK_CAPITAL] = 1;
        if ((GetKeyState(VK_CONTROL) & 0x8000) != 0) state[VK_CONTROL] = 0x80;
        if ((GetKeyState(VK_MENU) & 0x8000) != 0) state[VK_MENU] = 0x80;
        var sb = new StringBuilder(8);
        int n = ToUnicodeEx(k.vkCode, k.scanCode, state, sb, sb.Capacity, 4 /* do not modify key state */, hkl);
        return n == 1 ? sb[0] : null; // dead keys (n<0) and multi-char results are ignored safely
    }

    private string? ResolveText(Snippet s, IntPtr window)
    {
        var vars = VariableProcessor.GetPromptVariables(s.Content);
        var values = new Dictionary<string, string>();
        if (vars.Count > 0 && PromptProvider != null)
        {
            var r = PromptProvider(s, vars);
            if (r == null) return null; // user cancelled
            values = r;
            if (window != IntPtr.Zero) { SetForegroundWindow(window); Thread.Sleep(150); } // give focus back
        }
        return VariableProcessor.Resolve(s.Content, values);
    }

    private void Expand(MatchResult m, char terminator, IntPtr window)
    {
        try
        {
            // Wait until the user releases Shift/Alt so they don't corrupt the injected input.
            for (int i = 0; i < 20 && ((GetKeyState(VK_SHIFT) | GetKeyState(VK_MENU)) & 0x8000) != 0; i++) Thread.Sleep(10);

            // The abbreviation is still on screen; the terminator key was swallowed.
            var text = ResolveText(m.Snippet, window);
            if (text == null) { TypeTerminator(terminator); return; } // cancelled: leave the abbreviation as typed

            TextInjector.Backspaces(m.AbbreviationLength);
            TextInjector.InsertText(text);
            if (Options.KeepTerminator) TypeTerminator(terminator);
            _repo.RegisterUse(m.Snippet.Id, Math.Max(0, text.Length - m.AbbreviationLength), Options.StatsEnabled);
            Expanded?.Invoke(m.Snippet);
        }
        catch (Exception ex) { Error?.Invoke(ex); }
        finally { Thread.Sleep(30); _matcher.Reset(); _busy = false; }
    }

    private static void TypeTerminator(char t)
    {
        if (t == '\n')
        {
            var a = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = VK_RETURN } } };
            var b = new INPUT { type = INPUT_KEYBOARD, u = new InputUnion { ki = new KEYBDINPUT { wVk = VK_RETURN, dwFlags = KEYEVENTF_KEYUP } } };
            SendInput(2, new[] { a, b }, Marshal.SizeOf<INPUT>());
        }
        else TextInjector.InsertText(t.ToString());
    }

    private void WorkerLoop()
    {
        foreach (var job in _jobs.GetConsumingEnumerable())
        {
            try { job(); } catch (Exception ex) { Error?.Invoke(ex); _busy = false; }
        }
    }

    public void Dispose()
    {
        Stop();
        _repo.Changed -= Reload;
        _jobs.CompleteAdding();
    }
}
