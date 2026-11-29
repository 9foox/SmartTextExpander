using Microsoft.Data.Sqlite;
using SmartTextExpander.Core.Models;

namespace SmartTextExpander.Core.Data;

public sealed class DuplicateAbbreviationException(string abbreviation)
    : Exception($"الاختصار '{abbreviation}' مستخدم مسبقاً.");

public sealed class SnippetRepository(Database db)
{
    public event Action? Changed;

    private const string Cols = "id,name,abbreviation,content,description,group_id,is_enabled,is_favorite,auto_expand,created_at,use_count,last_used_at";

    private static DateTime ParseDate(string s) =>
        DateTime.Parse(s, null, System.Globalization.DateTimeStyles.RoundtripKind);

    private static Snippet Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0), Name = r.GetString(1), Abbreviation = r.GetString(2), Content = r.GetString(3),
        Description = r.GetString(4), GroupId = r.IsDBNull(5) ? null : r.GetInt64(5),
        IsEnabled = r.GetInt64(6) == 1, IsFavorite = r.GetInt64(7) == 1, AutoExpand = r.GetInt64(8) == 1,
        CreatedAt = ParseDate(r.GetString(9)), UseCount = (int)r.GetInt64(10),
        LastUsedAt = r.IsDBNull(11) ? null : ParseDate(r.GetString(11))
    };

    public List<Snippet> GetAll()
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = $"SELECT {Cols} FROM snippets ORDER BY name";
        using var r = cmd.ExecuteReader();
        var list = new List<Snippet>();
        while (r.Read()) list.Add(Map(r));
        return list;
    }

    public bool AbbreviationExists(string abbreviation, long? exceptId = null)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM snippets WHERE abbreviation=$a AND id<>$id";
        cmd.Parameters.AddWithValue("$a", abbreviation);
        cmd.Parameters.AddWithValue("$id", exceptId ?? -1);
        return (long)cmd.ExecuteScalar()! > 0;
    }

    public long Add(Snippet s, bool notify = true)
    {
        Validate(s);
        if (AbbreviationExists(s.Abbreviation)) throw new DuplicateAbbreviationException(s.Abbreviation);
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            INSERT INTO snippets(name,abbreviation,content,description,group_id,is_enabled,is_favorite,auto_expand,created_at,use_count)
            VALUES($n,$a,$c,$d,$g,$e,$f,$x,$t,$u); SELECT last_insert_rowid();
            """;
        Bind(cmd, s);
        cmd.Parameters.AddWithValue("$t", s.CreatedAt.ToUniversalTime().ToString("O"));
        cmd.Parameters.AddWithValue("$u", Math.Max(0, s.UseCount));
        s.Id = (long)cmd.ExecuteScalar()!;
        if (notify) Changed?.Invoke();
        return s.Id;
    }

    public void Update(Snippet s)
    {
        Validate(s);
        if (AbbreviationExists(s.Abbreviation, s.Id)) throw new DuplicateAbbreviationException(s.Abbreviation);
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = """
            UPDATE snippets SET name=$n,abbreviation=$a,content=$c,description=$d,group_id=$g,
            is_enabled=$e,is_favorite=$f,auto_expand=$x WHERE id=$id
            """;
        Bind(cmd, s);
        cmd.Parameters.AddWithValue("$id", s.Id);
        cmd.ExecuteNonQuery();
        Changed?.Invoke();
    }

    public void DeleteAll()
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM snippets";
        cmd.ExecuteNonQuery();
        Changed?.Invoke();
    }

    public void NotifyChanged() => Changed?.Invoke();

    public void Delete(long id)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM snippets WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
        Changed?.Invoke();
    }

    /// <summary>Records one use. Only counters are stored, never typed content.</summary>
    public void RegisterUse(long id, int charsSaved, bool statsEnabled = true)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE snippets SET use_count=use_count+1,last_used_at=$t WHERE id=$id";
        cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
        if (!statsEnabled) return;
        using var log = c.CreateCommand();
        log.CommandText = "INSERT INTO usage_log(snippet_id,used_at,chars_saved) VALUES($id,$t,$s)";
        log.Parameters.AddWithValue("$id", id);
        log.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("O"));
        log.Parameters.AddWithValue("$s", charsSaved);
        log.ExecuteNonQuery();
    }

    private static void Validate(Snippet s)
    {
        if (string.IsNullOrWhiteSpace(s.Abbreviation)) throw new ArgumentException("رمز الاختصار مطلوب.");
        if (s.Abbreviation.Any(char.IsWhiteSpace)) throw new ArgumentException("الاختصار لا يجوز أن يحتوي على مسافات.");
        if (s.Abbreviation.Length < 2) throw new ArgumentException("الاختصار قصير جداً (حرفان على الأقل).");
        if (string.IsNullOrEmpty(s.Content)) throw new ArgumentException("النص الكامل مطلوب.");
        if (string.IsNullOrWhiteSpace(s.Name)) s.Name = s.Abbreviation;
    }

    private static void Bind(SqliteCommand cmd, Snippet s)
    {
        cmd.Parameters.AddWithValue("$n", s.Name);
        cmd.Parameters.AddWithValue("$a", s.Abbreviation);
        cmd.Parameters.AddWithValue("$c", s.Content);
        cmd.Parameters.AddWithValue("$d", s.Description);
        cmd.Parameters.AddWithValue("$g", (object?)s.GroupId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$e", s.IsEnabled ? 1 : 0);
        cmd.Parameters.AddWithValue("$f", s.IsFavorite ? 1 : 0);
        cmd.Parameters.AddWithValue("$x", s.AutoExpand ? 1 : 0);
    }
}
