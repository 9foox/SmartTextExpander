using SmartTextExpander.Core.Models;

namespace SmartTextExpander.Core.Data;

public sealed class SettingsService
{
    private readonly Database _db;
    private readonly Dictionary<string, string> _v = new();
    private readonly object _lock = new();
    public event Action<string>? Changed;

    public const string DefaultHotkey = "Ctrl+Space";

    public SettingsService(Database db)
    {
        _db = db;
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT key,value FROM settings";
        using var r = cmd.ExecuteReader();
        while (r.Read()) _v[r.GetString(0)] = r.GetString(1);
    }

    private string Get(string key, string def) { lock (_lock) return _v.TryGetValue(key, out var v) ? v : def; }
    private bool GetBool(string key, bool def) => bool.TryParse(Get(key, def.ToString()), out var b) ? b : def;

    private void Put(string key, string value)
    {
        lock (_lock)
        {
            if (_v.TryGetValue(key, out var old) && old == value) return;
            _v[key] = value;
        }
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO settings(key,value) VALUES($k,$v) ON CONFLICT(key) DO UPDATE SET value=$v";
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.ExecuteNonQuery();
        Changed?.Invoke(key);
    }

    public bool StartWithWindows { get => GetBool("start_with_windows", false); set => Put("start_with_windows", value.ToString()); }
    public bool MinimizeToTray { get => GetBool("minimize_to_tray", true); set => Put("minimize_to_tray", value.ToString()); }
    public bool RunInBackground { get => GetBool("run_in_background", false); set => Put("run_in_background", value.ToString()); }
    public bool ShowNotification { get => GetBool("show_notification", false); set => Put("show_notification", value.ToString()); }
    public bool EngineEnabled { get => GetBool("engine_enabled", true); set => Put("engine_enabled", value.ToString()); }
    public bool KeepTerminator { get => GetBool("keep_terminator", true); set => Put("keep_terminator", value.ToString()); }
    public bool StatsEnabled { get => GetBool("stats_enabled", true); set => Put("stats_enabled", value.ToString()); }
    public bool AutoBackup { get => GetBool("auto_backup", true); set => Put("auto_backup", value.ToString()); }
    public bool ShowSplash { get => GetBool("show_splash", true); set => Put("show_splash", value.ToString()); }
    public string Theme { get => Get("theme", "light"); set => Put("theme", value == "dark" ? "dark" : "light"); }
    public string QuickHotkey { get => Get("quick_hotkey", DefaultHotkey); set => Put("quick_hotkey", value); }

    public string BackupDir
    {
        get { var v = Get("backup_dir", ""); return string.IsNullOrWhiteSpace(v) ? AppPaths.BackupDir : v; }
        set => Put("backup_dir", value);
    }

    public TerminatorMode Terminators
    {
        get => Enum.TryParse<TerminatorMode>(Get("terminator_mode", nameof(TerminatorMode.All)), out var m) ? m : TerminatorMode.All;
        set => Put("terminator_mode", value.ToString());
    }

    /// <summary>Resets settings only. Snippets, groups and statistics are untouched.</summary>
    public void ResetToDefaults()
    {
        string[] keys;
        lock (_lock) { keys = _v.Keys.ToArray(); _v.Clear(); }
        using var c = _db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM settings";
        cmd.ExecuteNonQuery();
        foreach (var k in keys) Changed?.Invoke(k);
    }
}
