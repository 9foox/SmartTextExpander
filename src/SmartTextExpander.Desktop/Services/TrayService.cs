using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using WinForms = System.Windows.Forms;

namespace SmartTextExpander.Desktop.Services;

public sealed class TrayService : IDisposable
{
    private readonly WinForms.NotifyIcon _icon;
    private readonly WinForms.ToolStripMenuItem _toggle;
    private readonly Icon _on, _off;

    public TrayService(Action openMain, Action openQuick, Action<bool> setEngine, Func<bool> isEngineOn, Action exit)
    {
        _on = MakeIcon(Color.FromArgb(47, 111, 237));
        _off = MakeIcon(Color.FromArgb(140, 148, 160));

        var menu = new WinForms.ContextMenuStrip { RightToLeft = WinForms.RightToLeft.Yes };
        menu.Items.Add("فتح لوحة التحكم", null, (_, _) => openMain());
        menu.Items.Add("فتح نافذة الاختصارات السريعة", null, (_, _) => openQuick());
        _toggle = new WinForms.ToolStripMenuItem("إيقاف المحرك");
        _toggle.Click += (_, _) => setEngine(!isEngineOn());
        menu.Items.Add(_toggle);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("خروج", null, (_, _) => exit());

        _icon = new WinForms.NotifyIcon { Text = "Smart Text Expander", Visible = true, ContextMenuStrip = menu, Icon = _on };
        _icon.DoubleClick += (_, _) => openMain();
        SetEngineState(isEngineOn());
    }

    public void SetEngineState(bool on)
    {
        _toggle.Text = on ? "إيقاف المحرك" : "تشغيل المحرك";
        _icon.Icon = on ? _on : _off;
        _icon.Text = on ? "Smart Text Expander — يعمل" : "Smart Text Expander — متوقف";
    }

    public void Balloon(string title, string text) => _icon.ShowBalloonTip(2500, title, text, WinForms.ToolTipIcon.Info);

    private static Icon MakeIcon(Color c)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = new GraphicsPath();
            path.AddArc(0, 0, 12, 12, 180, 90); path.AddArc(20, 0, 12, 12, 270, 90);
            path.AddArc(20, 20, 12, 12, 0, 90); path.AddArc(0, 20, 12, 12, 90, 90); path.CloseFigure();
            using var b = new SolidBrush(c);
            g.FillPath(b, path);
            using var f = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("T+", f, Brushes.White, new RectangleF(0, 0, 32, 32), sf);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    public void Dispose() { _icon.Visible = false; _icon.Dispose(); }
}
