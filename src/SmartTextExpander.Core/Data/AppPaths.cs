namespace SmartTextExpander.Core.Data;

/// <summary>Portable mode: if "portable.flag" sits next to the EXE, all data stays in .\Data</summary>
public static class AppPaths
{
    public static string BaseDir => AppContext.BaseDirectory;
    public static bool IsPortable => File.Exists(Path.Combine(BaseDir, "portable.flag"));

    public static string DataDir
    {
        get
        {
            var dir = IsPortable
                ? Path.Combine(BaseDir, "Data")
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SmartTextExpander");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static string DbPath => Path.Combine(DataDir, "smarttextexpander.db");
    public static string BackupDir
    {
        get { var d = Path.Combine(DataDir, "Backups"); Directory.CreateDirectory(d); return d; }
    }
}
