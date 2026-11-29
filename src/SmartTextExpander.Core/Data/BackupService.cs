using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using SmartTextExpander.Core.Models;

namespace SmartTextExpander.Core.Data;

public sealed record ImportResult(int Added, int Skipped, List<string> Errors);

public sealed class BackupService(SnippetRepository snippets, GroupRepository groups)
{
    private const string AppId = "SmartTextExpander";
    private const int FormatVersion = 1;

    private sealed class DtoGroup { public string Name { get; set; } = ""; public string Color { get; set; } = "#2F80ED"; public string Icon { get; set; } = "folder"; }
    private sealed class DtoSnippet
    {
        public string Name { get; set; } = "";
        public string Abbreviation { get; set; } = "";
        public string Content { get; set; } = "";
        public string Description { get; set; } = "";
        public string? Group { get; set; }
        public bool IsEnabled { get; set; } = true;
        public bool IsFavorite { get; set; }
        public bool AutoExpand { get; set; } = true;
        public int UseCount { get; set; }
        public DateTime? CreatedAt { get; set; }
    }
    private sealed class DtoFile
    {
        public string App { get; set; } = AppId;
        public int FormatVersion { get; set; } = BackupService.FormatVersion;
        public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
        public List<DtoGroup> Groups { get; set; } = new();
        public List<DtoSnippet> Snippets { get; set; } = new();
    }

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // ---------- export ----------
    private DtoFile Build()
    {
        var gs = groups.GetAll();
        var f = new DtoFile();
        f.Groups = gs.Select(g => new DtoGroup { Name = g.Name, Color = g.Color, Icon = g.Icon }).ToList();
        f.Snippets = snippets.GetAll().Select(s => new DtoSnippet
        {
            Name = s.Name, Abbreviation = s.Abbreviation, Content = s.Content, Description = s.Description,
            Group = gs.FirstOrDefault(g => g.Id == s.GroupId)?.Name,
            IsEnabled = s.IsEnabled, IsFavorite = s.IsFavorite, AutoExpand = s.AutoExpand,
            UseCount = s.UseCount, CreatedAt = s.CreatedAt
        }).ToList();
        return f;
    }

    public void ExportJson(string path)
    {
        EnsureDir(path);
        File.WriteAllText(path, JsonSerializer.Serialize(Build(), Json), new UTF8Encoding(false));
    }

    public void ExportCsv(string path)
    {
        EnsureDir(path);
        var sb = new StringBuilder();
        sb.Append("name,abbreviation,content,description,group,enabled,favorite\r\n");
        foreach (var s in Build().Snippets)
            sb.Append(string.Join(",", Q(s.Name), Q(s.Abbreviation), Q(s.Content), Q(s.Description), Q(s.Group ?? ""),
                s.IsEnabled ? "1" : "0", s.IsFavorite ? "1" : "0")).Append("\r\n");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true)); // BOM so Excel shows Arabic correctly
    }

    private static string Q(string v) => "\"" + v.Replace("\"", "\"\"") + "\"";
    private static void EnsureDir(string path) => Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

    // ---------- parse + validate (nothing is written here) ----------
    private static DtoFile Parse(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("الملف غير موجود.");
        var text = File.ReadAllText(path, Encoding.UTF8);
        try
        {
            return path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? ParseCsv(text) : ParseJson(text);
        }
        catch (JsonException) { throw new InvalidDataException("ملف النسخة الاحتياطية تالف أو بصيغة غير صحيحة."); }
    }

    private static DtoFile ParseJson(string text)
    {
        var f = JsonSerializer.Deserialize<DtoFile>(text, Json) ?? throw new InvalidDataException("الملف فارغ.");
        if (!string.Equals(f.App, AppId, StringComparison.Ordinal)) throw new InvalidDataException("هذا الملف ليس نسخة احتياطية من Smart Text Expander.");
        if (f.FormatVersion > FormatVersion) throw new InvalidDataException("نسخة الملف أحدث من هذا الإصدار من البرنامج.");
        f.Snippets ??= new(); f.Groups ??= new();
        return f;
    }

    private static DtoFile ParseCsv(string text)
    {
        var rows = CsvRows(text);
        if (rows.Count == 0) throw new InvalidDataException("الملف فارغ.");
        var header = rows[0].Select(h => h.Trim().TrimStart('\uFEFF').ToLowerInvariant()).ToList();
        int Col(string n) => header.IndexOf(n);
        int iN = Col("name"), iA = Col("abbreviation"), iC = Col("content");
        if (iA < 0 || iC < 0) throw new InvalidDataException("ملف CSV يجب أن يحتوي على الأعمدة: abbreviation و content على الأقل.");
        int iD = Col("description"), iG = Col("group"), iE = Col("enabled"), iF = Col("favorite");
        string At(List<string> r, int i) => i >= 0 && i < r.Count ? r[i] : "";
        var f = new DtoFile();
        foreach (var r in rows.Skip(1))
        {
            if (r.All(string.IsNullOrWhiteSpace)) continue;
            f.Snippets.Add(new DtoSnippet
            {
                Name = At(r, iN), Abbreviation = At(r, iA).Trim(), Content = At(r, iC), Description = At(r, iD),
                Group = string.IsNullOrWhiteSpace(At(r, iG)) ? null : At(r, iG).Trim(),
                IsEnabled = At(r, iE) is "" or "1" or "true" or "True",
                IsFavorite = At(r, iF) is "1" or "true" or "True"
            });
        }
        return f;
    }

    /// <summary>RFC-4180 style CSV reader (quotes, commas and line breaks inside fields).</summary>
    internal static List<List<string>> CsvRows(string text)
    {
        var rows = new List<List<string>>(); var row = new List<string>(); var cur = new StringBuilder();
        bool quoted = false, any = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (quoted)
            {
                if (c == '"') { if (i + 1 < text.Length && text[i + 1] == '"') { cur.Append('"'); i++; } else quoted = false; }
                else cur.Append(c);
            }
            else if (c == '"') { quoted = true; any = true; }
            else if (c == ',') { row.Add(cur.ToString()); cur.Clear(); any = true; }
            else if (c == '\r') { }
            else if (c == '\n') { row.Add(cur.ToString()); cur.Clear(); rows.Add(row); row = new(); any = false; }
            else { cur.Append(c); any = true; }
        }
        if (quoted) throw new InvalidDataException("ملف CSV غير مكتمل (علامة اقتباس مفتوحة).");
        if (any || cur.Length > 0) { row.Add(cur.ToString()); rows.Add(row); }
        return rows;
    }

    // ---------- import / restore ----------
    public ImportResult Import(string path) => Apply(Parse(path), preserveStats: false);

    /// <summary>Replaces ALL snippets with the backup's. A safety copy of the current data is made first.</summary>
    public ImportResult Restore(string path, string safetyDir)
    {
        var file = Parse(path);        // validate before touching anything
        CreateBackupNow(safetyDir, "before-restore");
        snippets.DeleteAll();
        return Apply(file, preserveStats: true);
    }

    private ImportResult Apply(DtoFile f, bool preserveStats)
    {
        var errors = new List<string>(); int added = 0, skipped = 0;
        var existing = new HashSet<string>(snippets.GetAll().Select(s => s.Abbreviation), StringComparer.OrdinalIgnoreCase);
        var colors = f.Groups.ToDictionary(g => g.Name.Trim(), g => g, StringComparer.OrdinalIgnoreCase);
        int row = 0;
        foreach (var d in f.Snippets)
        {
            row++;
            var abbr = (d.Abbreviation ?? "").Trim();
            if (abbr.Length < 2 || abbr.Any(char.IsWhiteSpace)) { errors.Add($"السطر {row}: اختصار غير صالح '{abbr}'"); continue; }
            if (string.IsNullOrEmpty(d.Content)) { errors.Add($"السطر {row}: النص فارغ للاختصار '{abbr}'"); continue; }
            if (!existing.Add(abbr)) { skipped++; continue; }   // duplicate (in DB or earlier in the file)
            long? gid = null;
            if (!string.IsNullOrWhiteSpace(d.Group))
            {
                var g = colors.GetValueOrDefault(d.Group.Trim());
                gid = groups.GetOrCreate(d.Group, g?.Color ?? "#2F80ED", g?.Icon ?? "folder");
            }
            snippets.Add(new Snippet
            {
                Name = string.IsNullOrWhiteSpace(d.Name) ? abbr : d.Name, Abbreviation = abbr, Content = d.Content,
                Description = d.Description ?? "", GroupId = gid, IsEnabled = d.IsEnabled, IsFavorite = d.IsFavorite,
                AutoExpand = d.AutoExpand, UseCount = preserveStats ? d.UseCount : 0,
                CreatedAt = preserveStats && d.CreatedAt.HasValue ? d.CreatedAt.Value : DateTime.UtcNow
            }, notify: false);
            added++;
        }
        snippets.NotifyChanged(); groups.NotifyChanged();
        return new ImportResult(added, skipped, errors);
    }

    // ---------- backups ----------
    public string CreateBackupNow(string dir, string prefix = "backup")
    {
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"{prefix}-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        ExportJson(path);
        return path;
    }

    /// <summary>One automatic backup per day; keeps the newest <paramref name="keep"/>.</summary>
    public string? AutoBackupIfDue(string dir, int keep = 14)
    {
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"auto-{DateTime.Now:yyyyMMdd}.json");
        if (File.Exists(path)) return null;
        ExportJson(path);
        foreach (var old in Directory.GetFiles(dir, "auto-*.json").OrderByDescending(x => x).Skip(keep))
            try { File.Delete(old); } catch { }
        return path;
    }

    public static IEnumerable<FileInfo> ListBackups(string dir) =>
        Directory.Exists(dir)
            ? new DirectoryInfo(dir).GetFiles("*.json").OrderByDescending(f => f.LastWriteTime)
            : Enumerable.Empty<FileInfo>();
}
