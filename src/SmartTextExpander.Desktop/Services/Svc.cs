using SmartTextExpander.Core.Data;
using SmartTextExpander.Engine;

namespace SmartTextExpander.Desktop.Services;

/// <summary>Single place that wires the database, repositories and the expansion engine together.</summary>
public static class Svc
{
    public static Database Db = null!;
    public static SnippetRepository Snippets = null!;
    public static GroupRepository Groups = null!;
    public static SettingsService Settings = null!;
    public static StatsService Stats = null!;
    public static BackupService Backup = null!;
    public static ExpansionEngine Engine = null!;

    public static void Init()
    {
        Db = new Database(AppPaths.DbPath);
        Snippets = new SnippetRepository(Db);
        Groups = new GroupRepository(Db);
        Settings = new SettingsService(Db);
        Stats = new StatsService(Db);
        Backup = new BackupService(Snippets, Groups);
        Engine = new ExpansionEngine(Snippets);
        ApplyEngineSettings();
        Settings.Changed += _ => ApplyEngineSettings();
        Engine.EnabledChanged += v => { if (Settings.EngineEnabled != v) Settings.EngineEnabled = v; };
    }

    private static void ApplyEngineSettings()
    {
        Engine.Options.StatsEnabled = Settings.StatsEnabled;
        Engine.Options.KeepTerminator = Settings.KeepTerminator;
        Engine.Options.Terminators = Settings.Terminators;
        if (Engine.IsEnabled != Settings.EngineEnabled) Engine.IsEnabled = Settings.EngineEnabled;
    }
}
