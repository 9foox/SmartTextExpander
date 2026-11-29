using System.Globalization;

namespace SmartTextExpander.Core.Data;

public sealed record StatsOverview(int Total, int Enabled, int Groups, long Uses);
public sealed record TopSnippet(string Name, string Abbreviation, int Count);
public sealed record RecentUse(string Name, string Abbreviation, DateTime AtLocal);
public sealed record Bucket(string Label, int Count);

public sealed class StatsService(Database db)
{
    /// <summary>Assumed typing speed used for the "time saved" estimate.</summary>
    public const int CharsPerMinute = 200;

    private long Scalar(string sql)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        var v = cmd.ExecuteScalar();
        return v is null or DBNull ? 0 : Convert.ToInt64(v, CultureInfo.InvariantCulture);
    }

    public StatsOverview GetOverview() => new(
        (int)Scalar("SELECT COUNT(*) FROM snippets"),
        (int)Scalar("SELECT COUNT(*) FROM snippets WHERE is_enabled=1"),
        (int)Scalar("SELECT COUNT(*) FROM groups"),
        Scalar("SELECT COALESCE(SUM(use_count),0) FROM snippets"));

    public List<TopSnippet> Top(int n)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT name,abbreviation,use_count FROM snippets WHERE use_count>0 ORDER BY use_count DESC, name LIMIT $n";
        cmd.Parameters.AddWithValue("$n", n);
        using var r = cmd.ExecuteReader();
        var l = new List<TopSnippet>();
        while (r.Read()) l.Add(new TopSnippet(r.GetString(0), r.GetString(1), (int)r.GetInt64(2)));
        return l;
    }

    public List<RecentUse> Recent(int n)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT s.name,s.abbreviation,l.used_at FROM usage_log l JOIN snippets s ON s.id=l.snippet_id ORDER BY l.id DESC LIMIT $n";
        cmd.Parameters.AddWithValue("$n", n);
        using var r = cmd.ExecuteReader();
        var l = new List<RecentUse>();
        while (r.Read())
            l.Add(new RecentUse(r.GetString(0), r.GetString(1),
                DateTime.Parse(r.GetString(2), null, DateTimeStyles.RoundtripKind).ToLocalTime()));
        return l;
    }

    private List<DateTime> UsageSince(DateTime sinceLocal)
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT used_at FROM usage_log WHERE used_at>=$s";
        cmd.Parameters.AddWithValue("$s", sinceLocal.ToUniversalTime().ToString("O"));
        using var r = cmd.ExecuteReader();
        var l = new List<DateTime>();
        while (r.Read()) l.Add(DateTime.Parse(r.GetString(0), null, DateTimeStyles.RoundtripKind).ToLocalTime());
        return l;
    }

    public List<Bucket> Daily(int days)
    {
        var start = DateTime.Today.AddDays(-(days - 1));
        var rows = UsageSince(start).GroupBy(d => d.Date).ToDictionary(g => g.Key, g => g.Count());
        return Enumerable.Range(0, days).Select(i => start.AddDays(i))
            .Select(d => new Bucket(d.ToString("MM/dd", CultureInfo.InvariantCulture), rows.GetValueOrDefault(d))).ToList();
    }

    public List<Bucket> Monthly(int months)
    {
        var first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-(months - 1));
        var rows = UsageSince(first).GroupBy(d => (d.Year, d.Month)).ToDictionary(g => g.Key, g => g.Count());
        return Enumerable.Range(0, months).Select(i => first.AddMonths(i))
            .Select(d => new Bucket(d.ToString("yyyy/MM", CultureInfo.InvariantCulture), rows.GetValueOrDefault((d.Year, d.Month)))).ToList();
    }

    public TimeSpan TimeSaved() => TimeSpan.FromMinutes(Scalar("SELECT COALESCE(SUM(chars_saved),0) FROM usage_log") / (double)CharsPerMinute);

    public void Clear()
    {
        using var c = db.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM usage_log; UPDATE snippets SET use_count=0, last_used_at=NULL;";
        cmd.ExecuteNonQuery();
    }
}
