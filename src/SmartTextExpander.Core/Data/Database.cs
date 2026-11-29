using Microsoft.Data.Sqlite;

namespace SmartTextExpander.Core.Data;

public sealed class Database
{
    public string ConnectionString { get; }

    public Database(string path)
    {
        ConnectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
        Initialize();
    }

    public SqliteConnection Open()
    {
        var c = new SqliteConnection(ConnectionString);
        c.Open();
        using var p = c.CreateCommand();
        p.CommandText = "PRAGMA foreign_keys=ON; PRAGMA journal_mode=WAL;";
        p.ExecuteNonQuery();
        return c;
    }

    private void Initialize()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
        CREATE TABLE IF NOT EXISTS schema_info (version INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS groups (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL UNIQUE,
            color TEXT NOT NULL DEFAULT '#2F80ED',
            icon TEXT NOT NULL DEFAULT 'folder');
        CREATE TABLE IF NOT EXISTS snippets (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            name TEXT NOT NULL,
            abbreviation TEXT NOT NULL UNIQUE COLLATE NOCASE,
            content TEXT NOT NULL,
            description TEXT NOT NULL DEFAULT '',
            group_id INTEGER REFERENCES groups(id) ON DELETE SET NULL,
            is_enabled INTEGER NOT NULL DEFAULT 1,
            is_favorite INTEGER NOT NULL DEFAULT 0,
            auto_expand INTEGER NOT NULL DEFAULT 1,
            created_at TEXT NOT NULL,
            use_count INTEGER NOT NULL DEFAULT 0,
            last_used_at TEXT);
        CREATE TABLE IF NOT EXISTS usage_log (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            snippet_id INTEGER NOT NULL REFERENCES snippets(id) ON DELETE CASCADE,
            used_at TEXT NOT NULL,
            chars_saved INTEGER NOT NULL DEFAULT 0);
        CREATE TABLE IF NOT EXISTS settings (key TEXT PRIMARY KEY, value TEXT NOT NULL);
        INSERT INTO schema_info(version) SELECT 1 WHERE NOT EXISTS (SELECT 1 FROM schema_info);
        """;
        cmd.ExecuteNonQuery();

        using var count = c.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM groups";
        if ((long)count.ExecuteScalar()! == 0)
        {
            string[] defaults = { "الردود الجاهزة", "خدمة العملاء", "رسائل WhatsApp", "الترحيب والتعريف",
                "الشكاوى والاعتذارات", "التنبيهات الإدارية", "التوقيعات", "العناوين والنصوص المتكررة", "العمل الشخصي" };
            foreach (var g in defaults)
            {
                using var ins = c.CreateCommand();
                ins.CommandText = "INSERT INTO groups(name) VALUES($n)";
                ins.Parameters.AddWithValue("$n", g);
                ins.ExecuteNonQuery();
            }
        }
    }
}
