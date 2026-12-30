using System.Windows;
using System.Windows.Controls;
using Komoo.Core;

namespace Komoo.App;

internal sealed class BookmarkManagerWindow : Window
{
    private readonly BrowserSessionManager _session;
    private readonly ListBox _items = new();
    private readonly TextBox _title = new();
    private readonly TextBox _url = new();
    private readonly TextBox _folder = new();
    private readonly string _language;
    private readonly Action<string> _navigate;
    private readonly string _currentUrl;
    private readonly string _currentTitle;

    public BookmarkManagerWindow(Window owner, BrowserSessionManager session, string language,
        Action<string> navigate, string currentUrl, string currentTitle)
    {
        Owner = owner;
        _session = session;
        _language = language;
        _navigate = navigate;
        _currentUrl = currentUrl;
        _currentTitle = currentTitle;
        Title = language == "ar" ? "إدارة المفضلة" : "Manage bookmarks";
        Width = 760; Height = 560; MinWidth = 560; MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = owner.Background;
        FlowDirection = language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

        _items.DisplayMemberPath = nameof(BookmarkEntry.Title);
        _items.SelectionChanged += (_, _) => LoadSelected();
        _title.Margin = _url.Margin = _folder.Margin = new Thickness(0, 4, 0, 4);
        _title.ToolTip = language == "ar" ? "اسم المفضلة" : "Bookmark title";
        _url.ToolTip = language == "ar" ? "الرابط" : "URL";
        _folder.ToolTip = language == "ar" ? "المجلد (اختياري)" : "Folder (optional)";

        var fields = new StackPanel { Margin = new Thickness(8) };
        fields.Children.Add(_title); fields.Children.Add(_url); fields.Children.Add(_folder);
        var buttons = new WrapPanel { Margin = new Thickness(8) };
        AddButton(buttons, language == "ar" ? "إضافة الصفحة الحالية" : "Add current page", AddCurrent);
        AddButton(buttons, language == "ar" ? "حفظ التعديلات" : "Save changes", SaveSelected);
        AddButton(buttons, language == "ar" ? "فتح" : "Open", OpenSelected);
        AddButton(buttons, language == "ar" ? "حذف" : "Delete", DeleteSelected);
        AddButton(buttons, language == "ar" ? "إغلاق" : "Close", () => Close());

        var root = new DockPanel { Margin = new Thickness(10) };
        DockPanel.SetDock(fields, Dock.Top); root.Children.Add(fields);
        DockPanel.SetDock(buttons, Dock.Bottom); root.Children.Add(buttons);
        root.Children.Add(_items);
        Content = root;
        Refresh();
    }

    private void AddButton(Panel panel, string text, Action action)
    {
        var button = new Button { Content = text, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(3) };
        button.Click += (_, _) => action();
        panel.Children.Add(button);
    }

    private void Refresh(Guid? selectId = null)
    {
        _items.ItemsSource = null;
        _items.ItemsSource = _session.State.Bookmarks.OrderBy(item => item.Folder).ThenBy(item => item.Title).ToArray();
        if (selectId is Guid id)
            _items.SelectedItem = _session.State.Bookmarks.FirstOrDefault(item => item.Id == id);
    }

    private void LoadSelected()
    {
        if (_items.SelectedItem is not BookmarkEntry item) return;
        _title.Text = item.Title; _url.Text = item.Url; _folder.Text = item.Folder;
    }

    private void AddCurrent()
    {
        if (!Uri.TryCreate(_currentUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) return;
        if (!_session.AddBookmark(_currentUrl, _currentTitle)) return;
        Refresh(_session.State.Bookmarks.LastOrDefault(item =>
            string.Equals(item.Url, _currentUrl, StringComparison.OrdinalIgnoreCase))?.Id);
    }

    private void SaveSelected()
    {
        if (_items.SelectedItem is not BookmarkEntry item) return;
        if (!_session.UpdateBookmark(item.Id, _title.Text.Trim(), _url.Text.Trim(), _folder.Text.Trim()))
        {
            MessageBox.Show(this, _language == "ar"
                ? "الرابط غير صالح أو مستخدم في مفضلة أخرى." : "The URL is invalid or already used by another bookmark.",
                "KOMOO");
            return;
        }
        Refresh(item.Id);
    }

    private void OpenSelected()
    {
        if (_items.SelectedItem is BookmarkEntry item) { _navigate(item.Url); Close(); }
    }

    private void DeleteSelected()
    {
        if (_items.SelectedItem is not BookmarkEntry item) return;
        _session.RemoveBookmark(item.Id);
        _title.Clear(); _url.Clear(); _folder.Clear();
        Refresh();
    }
}
