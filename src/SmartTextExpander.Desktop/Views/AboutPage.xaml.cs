using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Views;

public partial class AboutPage : UserControl
{
    public AboutPage()
    {
        InitializeComponent();
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        NameText.Text = DeveloperInfo.ProgramName;
        SloganText.Text = DeveloperInfo.Slogan;
        VersionText.Text = $"الإصدار {(v == null ? "1.0.0" : $"{v.Major}.{v.Minor}.{v.Build}")}   •   سنة التطوير {DeveloperInfo.Year}";
        IntroText.Text = DeveloperInfo.Intro;
        DevName.Text = DeveloperInfo.Name;
        InstaText.Text = "Instagram  " + DeveloperInfo.InstagramHandle;
        WaText.Text = "WhatsApp  " + DeveloperInfo.WhatsAppNumber;
        RightsText.Text = DeveloperInfo.Rights;
        NoticeText.Text = DeveloperInfo.Notice;
        FooterText.Text = DeveloperInfo.Footer;
    }

    private static void Open(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { UiHelper.Error("تعذر فتح الرابط: " + ex.Message); }
    }

    private void Instagram_Click(object s, RoutedEventArgs e) => Open(DeveloperInfo.InstagramUrl);
    private void WhatsApp_Click(object s, RoutedEventArgs e) => Open(DeveloperInfo.WhatsAppUrl);

    private void Copy_Click(object s, RoutedEventArgs e)
    {
        try { Clipboard.SetText(DeveloperInfo.WhatsAppNumber); UiHelper.Info("تم نسخ الرقم: " + DeveloperInfo.WhatsAppNumber); }
        catch (Exception ex) { UiHelper.Error("تعذر النسخ: " + ex.Message); }
    }
}
