using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SmartTextExpander.Core.Data;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Views;

public partial class BackupPage : UserControl
{
    private sealed record BackupItem(string Path, string Name, string Info);

    public BackupPage() { InitializeComponent(); Loaded += (_, _) => Load(); }

    private void Load()
    {
        AutoCheck.IsChecked = Svc.Settings.AutoBackup;
        DirBox.Text = Svc.Settings.BackupDir;
        BackupList.ItemsSource = BackupService.ListBackups(Svc.Settings.BackupDir)
            .Select(f => new BackupItem(f.FullName, f.Name, f.LastWriteTime.ToString("yyyy/MM/dd HH:mm") + "  •  " + (f.Length / 1024 + 1) + " KB")).ToList();
    }

    private static string Stamp() => DateTime.Now.ToString("yyyyMMdd-HHmm");

    private void Run(Action a)
    {
        try { a(); } catch (Exception ex) { UiHelper.Error(ex.Message); }
    }

    private void ExportJson_Click(object s, RoutedEventArgs e) => Run(() =>
    {
        var d = new SaveFileDialog { Filter = "JSON|*.json", FileName = $"snippets-{Stamp()}.json" };
        if (d.ShowDialog() != true) return;
        Svc.Backup.ExportJson(d.FileName); UiHelper.Info("تم تصدير الاختصارات بنجاح.");
    });

    private void ExportCsv_Click(object s, RoutedEventArgs e) => Run(() =>
    {
        var d = new SaveFileDialog { Filter = "CSV|*.csv", FileName = $"snippets-{Stamp()}.csv" };
        if (d.ShowDialog() != true) return;
        Svc.Backup.ExportCsv(d.FileName); UiHelper.Info("تم تصدير الاختصارات بنجاح (يمكن فتح الملف في Excel).");
    });

    private void Import_Click(object s, RoutedEventArgs e) => Run(() =>
    {
        var d = new OpenFileDialog { Filter = "JSON / CSV|*.json;*.csv" };
        if (d.ShowDialog() != true) return;
        var r = Svc.Backup.Import(d.FileName);
        var msg = $"تمت إضافة {r.Added} اختصار، وتم تجاهل {r.Skipped} مكرر.";
        if (r.Errors.Count > 0) msg += $"\nتعذر استيراد {r.Errors.Count} سطر:\n" + string.Join("\n", r.Errors.Take(8));
        UiHelper.Info(msg);
        Load();
    });

    private void Auto_Click(object s, RoutedEventArgs e) => Svc.Settings.AutoBackup = AutoCheck.IsChecked == true;

    private void ChangeDir_Click(object s, RoutedEventArgs e)
    {
        var d = new OpenFolderDialog { Title = "اختر مجلد النسخ الاحتياطية" };
        if (d.ShowDialog() != true) return;
        Svc.Settings.BackupDir = d.FolderName; Load();
    }

    private void BackupNow_Click(object s, RoutedEventArgs e) => Run(() =>
    {
        var p = Svc.Backup.CreateBackupNow(Svc.Settings.BackupDir);
        UiHelper.Info("تم إنشاء النسخة الاحتياطية:\n" + p); Load();
    });

    private void DoRestore(string path) => Run(() =>
    {
        if (!UiHelper.Confirm("ستُستبدل جميع الاختصارات الحالية بمحتوى هذه النسخة. (تُحفظ نسخة أمان تلقائياً). هل تريد المتابعة؟")) return;
        var r = Svc.Backup.Restore(path, Svc.Settings.BackupDir);
        var msg = $"تمت الاستعادة: {r.Added} اختصار.";
        if (r.Errors.Count > 0) msg += $"\nتم تجاهل {r.Errors.Count} سطر غير صالح.";
        UiHelper.Info(msg); Load();
    });

    private void RestoreSelected_Click(object s, RoutedEventArgs e)
    {
        if (BackupList.SelectedItem is BackupItem b) DoRestore(b.Path); else UiHelper.Info("اختر نسخة من القائمة أولاً.");
    }

    private void RestoreFile_Click(object s, RoutedEventArgs e)
    {
        var d = new OpenFileDialog { Filter = "نسخة احتياطية JSON|*.json" };
        if (d.ShowDialog() == true) DoRestore(d.FileName);
    }
}
