using System.Windows;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Dialogs;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
        NameText.Text = DeveloperInfo.ProgramName;
        SloganText.Text = DeveloperInfo.Slogan;
        DevText.Text = "تم التطوير بواسطة " + DeveloperInfo.Name + ".";
    }
}
