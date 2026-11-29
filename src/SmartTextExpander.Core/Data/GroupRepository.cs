using Microsoft.Data.Sqlite;
using SmartTextExpander.Core.Models;

namespace SmartTextExpander.Core.Data;

public sealed class GroupRepository(Database db)
{
    public event Action? Changed;
    public void NotifyChanged() => Changed?.Invoke();

    public List<Group> GetAll()
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id,name,color,icon FROM groups ORDER BY id";
        using var r = cmd.ExecuteReader();
        var list = new List<Group>();
        while (r.Read()) list.Add(new Group { Id = r.GetInt64(0), Name = r.GetString(1), Color = r.GetString(2), Icon = r.GetString(3) });
        return list;
    }

    public long Add(string name, string color = "#2F80ED", string icon = "folder", bool notify = true)
    {
        name = name.Trim();
        if (name.Length == 0) throw new ArgumentException("اسم المجموعة مطلوب.");
        try
        {
            using var c = db.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT INTO groups(name,color,icon) VALUES($n,$c,$i); SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$n", name);
            cmd.Parameters.AddWithValue("$c", color);
            cmd.Parameters.AddWithValue("$i", icon);
            var id = (long)cmd.ExecuteScalar()!;
            if (notify) Changed?.Invoke();
            return id;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new ArgumentException("اسم المجموعة مستخدم مسبقاً.");
        }
    }

    public void Update(Group g)
    {
        if (string.IsNullOrWhiteSpace(g.Name)) throw new ArgumentException("اسم المجموعة مطلوب.");
        try
        {
            using var c = db.Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "UPDATE groups SET name=$n,color=$c,icon=$i WHERE id=$id";
            cmd.Parameters.AddWithValue("$n", g.Name.Trim());
            cmd.Parameters.AddWithValue("$c", g.Color);
            cmd.Parameters.AddWithValue("$i", g.Icon);
            cmd.Parameters.AddWithValue("$id", g.Id);
            cmd.ExecuteNonQuery();
            Changed?.Invoke();
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            throw new ArgumentException("اسم المجموعة مستخدم مسبقاً.");
        }
    }

    /// <summary>Deleting a group keeps its snippets (they become ungrouped).</summary>
    public void Delete(long id)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM groups WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
        Changed?.Invoke();
    }

    public int CountSnippets(long id)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM snippets WHERE group_id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        return (int)(long)cmd.ExecuteScalar()!;
    }

    public long GetOrCreate(string name, string color = "#2F80ED", string icon = "folder")
    {
        name = name.Trim();
        var found = GetAll().FirstOrDefault(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase));
        return found?.Id ?? Add(name, color, icon, notify: false);
    }
}
