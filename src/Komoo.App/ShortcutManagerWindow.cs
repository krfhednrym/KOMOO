using System.Windows;
using System.Windows.Controls;
using Komoo.Core;

namespace Komoo.App;

internal sealed class ShortcutManagerWindow : Window
{
    private readonly List<HomeShortcut> _shortcuts;
    private readonly ListBox _items = new();
    private readonly TextBox _title = new();
    private readonly TextBox _url = new();
    private readonly string _language;

    public ShortcutManagerWindow(Window owner, List<HomeShortcut> shortcuts, string language)
    {
        Owner = owner; _shortcuts = shortcuts; _language = language;
        Title = language == "ar" ? "إدارة اختصارات الرئيسية" : "Manage home shortcuts";
        Width = 620; Height = 470; MinWidth = 480; MinHeight = 340;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = owner.Background;
        FlowDirection = language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        _items.DisplayMemberPath = nameof(HomeShortcut.Title);
        _items.SelectionChanged += (_, _) => LoadSelected();
        _title.ToolTip = language == "ar" ? "اسم الاختصار" : "Shortcut title";
        _url.ToolTip = language == "ar" ? "رابط يبدأ بـ https:// أو http://" : "URL starting with https:// or http://";
        _title.Margin = _url.Margin = new Thickness(0, 4, 0, 4);
        var fields = new StackPanel { Margin = new Thickness(8) };
        fields.Children.Add(_title); fields.Children.Add(_url);
        var buttons = new WrapPanel { Margin = new Thickness(8) };
        AddButton(buttons, language == "ar" ? "إضافة" : "Add", Add);
        AddButton(buttons, language == "ar" ? "حفظ" : "Save", Save);
        AddButton(buttons, language == "ar" ? "حذف" : "Delete", Delete);
        AddButton(buttons, language == "ar" ? "إغلاق" : "Close", () => { DialogResult = true; Close(); });
        var root = new DockPanel { Margin = new Thickness(10) };
        DockPanel.SetDock(fields, Dock.Top); root.Children.Add(fields);
        DockPanel.SetDock(buttons, Dock.Bottom); root.Children.Add(buttons);
        root.Children.Add(_items); Content = root;
        Refresh();
    }

    private void AddButton(Panel panel, string text, Action action)
    {
        var button = new Button { Content = text, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(3) };
        button.Click += (_, _) => action(); panel.Children.Add(button);
    }
    private void Refresh(int index = -1)
    {
        _items.ItemsSource = null; _items.ItemsSource = _shortcuts.ToArray();
        if (index >= 0 && index < _items.Items.Count) _items.SelectedIndex = index;
    }
    private void LoadSelected()
    {
        if (_items.SelectedItem is not HomeShortcut item) return;
        _title.Text = item.Title; _url.Text = item.Url;
    }
    private void Add()
    {
        if (!TryUrl(out var url) || string.IsNullOrWhiteSpace(_title.Text)) return;
        if (_shortcuts.Count >= 100) return;
        _shortcuts.Add(new HomeShortcut { Title = _title.Text.Trim()[..Math.Min(_title.Text.Trim().Length, 80)], Url = url });
        Refresh(_shortcuts.Count - 1);
    }
    private void Save()
    {
        if (_items.SelectedItem is not HomeShortcut item || !TryUrl(out var url) || string.IsNullOrWhiteSpace(_title.Text)) return;
        item.Title = _title.Text.Trim()[..Math.Min(_title.Text.Trim().Length, 80)];
        item.Url = url; Refresh(_shortcuts.IndexOf(item));
    }
    private void Delete()
    {
        if (_items.SelectedItem is not HomeShortcut item) return;
        var index = _shortcuts.IndexOf(item); _shortcuts.Remove(item);
        _title.Clear(); _url.Clear(); Refresh(Math.Min(index, _shortcuts.Count - 1));
    }
    private bool TryUrl(out string url)
    {
        url = _url.Text.Trim();
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        { url = uri.AbsoluteUri; return true; }
        MessageBox.Show(this, _language == "ar" ? "أدخل رابط HTTP أو HTTPS صحيح." : "Enter a valid HTTP or HTTPS URL.", "KOMOO");
        return false;
    }
}
