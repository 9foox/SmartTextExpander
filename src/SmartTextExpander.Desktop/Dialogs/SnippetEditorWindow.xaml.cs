using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SmartTextExpander.Core.Data;
using SmartTextExpander.Core.Matching;
using SmartTextExpander.Core.Models;
using SmartTextExpander.Desktop.Services;

namespace SmartTextExpander.Desktop.Dialogs;

public partial class SnippetEditorWindow : Window
{
    private sealed record GroupItem(long Id, string Name);
    private readonly Snippet? _editing;

    /// <param name="template">Used to pre-fill a NEW snippet (e.g. duplicate); ignored when editing.</param>
    public SnippetEditorWindow(Snippet? editing = null, long? presetGroupId = null)
    {
        InitializeComponent();
        _editing = editing;
        Title = editing == null ? "إضافة اختصار جديد" : "تعديل الاختصار";
        Heading.Text = Title;

        var items = new List<GroupItem> { new(0, "— بدون مجموعة —") };
        items.AddRange(Svc.Groups.GetAll().Select(g => new GroupItem(g.Id, g.Name)));
        GroupCombo.ItemsSource = items;
        GroupCombo.SelectedValue = editing?.GroupId ?? presetGroupId ?? 0L;

        if (editing != null)
        {
            NameBox.Text = editing.Name; AbbrBox.Text = editing.Abbreviation; DescBox.Text = editing.Description;
            ContentBox.Text = editing.Content; EnabledCheck.IsChecked = editing.IsEnabled;
            AutoCheck.IsChecked = editing.AutoExpand; FavCheck.IsChecked = editing.IsFavorite;
        }

        foreach (var (label, token) in new[] { ("التاريخ", "{date}"), ("الوقت", "{time}"), ("اليوم", "{day}"), ("الشهر", "{month}"),
                     ("السنة", "{year}"), ("اسم العميل", "{customer_name}"), ("رقم الطلب", "{order_number}") })
            VarButtons.Children.Add(MakeVarButton(label, () => Insert(token)));
        VarButtons.Children.Add(MakeVarButton("متغير مخصص…", CustomVariable));

        Loaded += (_, _) => { NameBox.Focus(); UpdatePreview(); };
    }

    private static Button MakeVarButton(string text, Action click)
    {
        var b = new Button { Content = text, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(10, 4, 10, 4) };
        b.Style = (Style)Application.Current.FindResource("GhostButton");
        b.Click += (_, _) => click();
        return b;
    }

    private void Insert(string token)
    {
        ContentBox.SelectedText = token;
        ContentBox.CaretIndex = ContentBox.SelectionStart + ContentBox.SelectionLength;
        ContentBox.SelectionLength = 0;
        ContentBox.Focus();
    }

    private void CustomVariable()
    {
        var dlg = new InputDialog("متغير مخصص", "اسم المتغير (أحرف إنجليزية وأرقام و _ ، مثال: product_name)", "",
            v => VariableProcessor.IsValidName(v) ? null : "اسم غير صالح: استخدم أحرفاً إنجليزية وأرقاماً و _ فقط، ويبدأ بحرف.") { Owner = this };
        if (dlg.ShowDialog() == true) Insert("{" + dlg.Value + "}");
    }

    private void Content_TextChanged(object sender, TextChangedEventArgs e) => UpdatePreview();

    private void UpdatePreview()
    {
        if (PreviewText == null) return;
        var text = ContentBox.Text;
        var vars = VariableProcessor.GetPromptVariables(text);
        var fake = vars.ToDictionary(v => v, v => "«" + VariableProcessor.DisplayName(v) + "»");
        PreviewText.Text = text.Length == 0 ? "(سيظهر النص النهائي هنا)" : VariableProcessor.Resolve(text, fake);
        VarsText.Text = vars.Count == 0 ? "" : "سيطلب البرنامج عند الاستبدال: " + string.Join("، ", vars.Select(VariableProcessor.DisplayName));
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = "";
        var gid = GroupCombo.SelectedValue is long l && l != 0 ? l : (long?)null;
        var s = _editing ?? new Snippet();
        s.Name = NameBox.Text.Trim(); s.Abbreviation = AbbrBox.Text.Trim(); s.Content = ContentBox.Text;
        s.Description = DescBox.Text.Trim(); s.GroupId = gid;
        s.IsEnabled = EnabledCheck.IsChecked == true; s.AutoExpand = AutoCheck.IsChecked == true; s.IsFavorite = FavCheck.IsChecked == true;
        try
        {
            if (_editing == null) Svc.Snippets.Add(s); else Svc.Snippets.Update(s);
            DialogResult = true;
        }
        catch (DuplicateAbbreviationException ex) { ErrorText.Text = ex.Message; AbbrBox.Focus(); }
        catch (ArgumentException ex) { ErrorText.Text = ex.Message; }
        catch (Exception ex) { ErrorText.Text = "تعذر الحفظ: " + ex.Message; }
    }
}
