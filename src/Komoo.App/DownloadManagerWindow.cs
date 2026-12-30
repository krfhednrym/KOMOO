using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Komoo.Core.Downloads;

namespace Komoo.App;

public sealed class DownloadManagerWindow : Window
{
    private readonly DownloadQueue _queue;
    private readonly string _defaultFolder;
    private readonly TextBox _url = new() { MinWidth = 360, Margin = new Thickness(0, 4, 0, 8) };
    private readonly TextBox _fileName = new() { MinWidth = 220, Margin = new Thickness(0, 4, 8, 8) };
    private readonly TextBox _folder = new() { Margin = new Thickness(0, 4, 8, 8), IsReadOnly = true };
    private readonly Button _add = new() { MinWidth = 90, Margin = new Thickness(0, 4, 0, 8) };
    private readonly Button _browse = new() { MinWidth = 90, Margin = new Thickness(0, 4, 0, 8) };
    private readonly StackPanel _items = new() { Margin = new Thickness(0, 8, 0, 8) };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
    private readonly string _language;
    private bool _closing;
    private bool _allowClose;

    public DownloadManagerWindow(string dataFolder, string language)
    {
        _language = language == "ar" ? "ar" : "en";
        _defaultFolder = Path.Combine(dataFolder, "Downloads");
        Directory.CreateDirectory(_defaultFolder);
        _folder.Text = _defaultFolder;
        _url.ToolTip = _language == "ar"
            ? "تنبيه: قد يحتوي الرابط على رموز وصول مؤقتة؛ تُحفظ قائمة التنزيل محليًا لاستئنافها."
            : "Note: URLs may contain temporary access tokens; the queue is stored locally so downloads can resume.";

        Title = Text("title");
        Width = 820;
        Height = 650;
        MinWidth = 620;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FlowDirection = _language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Background = (Brush)Application.Current.FindResource("Back");
        Foreground = (Brush)Application.Current.FindResource("Fore");
        System.Windows.Automation.AutomationProperties.SetAutomationId(this, "KOMOO.DownloadManagerWindow");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_url, "KOMOO.DownloadUrl");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_fileName, "KOMOO.DownloadFileName");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_folder, "KOMOO.DownloadFolder");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_add, "KOMOO.AddDownload");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_browse, "KOMOO.BrowseDownloadFolder");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_items, "KOMOO.DownloadQueue");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_status, "KOMOO.DownloadStatus");

        var aria2Path = Path.Combine(AppContext.BaseDirectory, "tools", "aria2c.exe");
        var queuePath = Path.Combine(dataFolder, "downloads", "queue.json");
        var downloader = new Aria2Downloader(aria2Path);
        _queue = new DownloadQueue(queuePath, downloader.RunAsync, parallel: 2);
        _queue.Changed += RefreshItems;

        var root = new DockPanel { Margin = new Thickness(16) };
        var form = new StackPanel();
        form.Children.Add(new TextBlock { Text = Text("url"), FontWeight = FontWeights.SemiBold });
        form.Children.Add(_url);
        var fileRow = new DockPanel();
        DockPanel.SetDock(_fileName, Dock.Left);
        fileRow.Children.Add(_fileName);
        fileRow.Children.Add(new TextBlock { Text = Text("fileName"), VerticalAlignment = VerticalAlignment.Center });
        form.Children.Add(fileRow);
        var folderRow = new DockPanel();
        DockPanel.SetDock(_browse, Dock.Right);
        folderRow.Children.Add(_browse);
        folderRow.Children.Add(_folder);
        form.Children.Add(new TextBlock { Text = Text("folder"), FontWeight = FontWeights.SemiBold });
        form.Children.Add(folderRow);
        _add.Content = Text("add");
        _add.HorizontalAlignment = HorizontalAlignment.Left;
        form.Children.Add(_add);
        form.Children.Add(_status);
        DockPanel.SetDock(form, Dock.Top);
        root.Children.Add(form);

        var queueHeader = new TextBlock
        {
            Text = Text("queue"),
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 10, 0, 4)
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(queueHeader, "KOMOO.DownloadQueue");
        DockPanel.SetDock(queueHeader, Dock.Top);
        root.Children.Add(queueHeader);

        var scroll = new ScrollViewer
        {
            Content = _items,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        root.Children.Add(scroll);
        Content = root;

        _browse.Content = Text("browse");
        _browse.Click += (_, _) =>
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog { Title = Text("chooseFolder"), InitialDirectory = _folder.Text };
            if (dialog.ShowDialog(this) == true) _folder.Text = dialog.FolderName;
        };
        _add.Click += (_, _) => AddDownload();
        _url.KeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; AddDownload(); }
        };
        _status.Text = _queue.PersistenceError ?? Text(File.Exists(aria2Path) ? "ready" : "engineMissing");
        _add.IsEnabled = File.Exists(aria2Path);
        Closing += async (_, e) =>
        {
            if (_allowClose) return;
            e.Cancel = true;
            if (_closing) return;
            _closing = true;
            _queue.Changed -= RefreshItems;
            await _queue.CloseAsync();
            _allowClose = true;
            Close();
        };
        RefreshItems();
    }

    private void AddDownload()
    {
        if (!Uri.TryCreate(_url.Text.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            _status.Text = Text("invalidUrl");
            return;
        }

        var name = _fileName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
            name = Path.GetFileName(uri.LocalPath);
        if (string.IsNullOrWhiteSpace(name))
            name = "download.bin";

        try
        {
            _queue.Add(uri, _folder.Text, name);
            _url.Clear();
            _fileName.Clear();
            _status.Text = _queue.PersistenceError ?? Text("added");
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
        {
            _status.Text = Text("addFailed") + e.Message;
        }
    }

    private void RefreshItems()
    {
        if (_closing || !Dispatcher.CheckAccess())
        {
            if (!_closing) Dispatcher.BeginInvoke(new Action(RefreshItems));
            return;
        }

        _items.Children.Clear();
        foreach (var item in _queue.Items.Reverse())
        {
            var row = new Border
            {
                BorderBrush = (Brush)Application.Current.FindResource("Surface"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(8),
                Margin = new Thickness(0, 0, 0, 4)
            };
            var layout = new DockPanel();
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            var pause = new Button { Content = item.State == DownloadState.Running ? Text("pause") : Text("resume"), Margin = new Thickness(4, 0, 0, 0), MinWidth = 72 };
            var remove = new Button { Content = Text("remove"), Margin = new Thickness(4, 0, 0, 0), MinWidth = 72 };
            System.Windows.Automation.AutomationProperties.SetAutomationId(pause, "KOMOO.DownloadPauseResume");
            System.Windows.Automation.AutomationProperties.SetAutomationId(remove, "KOMOO.DownloadRemove");
            pause.IsEnabled = item.State is DownloadState.Running or DownloadState.Queued or DownloadState.Paused or DownloadState.Failed;
            pause.Click += (_, _) =>
            {
                if (item.State is DownloadState.Running or DownloadState.Queued) _queue.Pause(item.Id);
                else _queue.Resume(item.Id);
            };
            remove.IsEnabled = item.State is not DownloadState.Running;
            remove.Click += (_, _) => _queue.Remove(item.Id);
            actions.Children.Add(pause);
            actions.Children.Add(remove);
            DockPanel.SetDock(actions, Dock.Right);
            layout.Children.Add(actions);

            var details = new StackPanel();
            var title = new TextBlock { Text = item.FileName, FontWeight = FontWeights.SemiBold };
            System.Windows.Automation.AutomationProperties.SetAutomationId(title, "KOMOO.DownloadItem");
            details.Children.Add(title);
            var host = Uri.TryCreate(item.Url, UriKind.Absolute, out var itemUri) ? itemUri.Host : Text("invalidSavedUrl");
            var progress = item.Progress;
            var outcomeText = item.State == DownloadState.Failed && item.Outcome is not null
                ? " · " + Text(item.Outcome.Value.ToString()) : "";
            var progressText = progress is null
                ? $"{host} · {Text(item.State.ToString())}"
                : $"{host} · {Text(item.State.ToString())} · {progress.Percent}% · {progress.Speed} · {Text("connections")}: {progress.Connections}";
            progressText += outcomeText;
            details.Children.Add(new TextBlock
            {
                Text = progressText,
                Foreground = Brushes.LightGray,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            if (item.State is DownloadState.Running or DownloadState.Completed)
            {
                var bar = new ProgressBar
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = item.State == DownloadState.Completed ? 100 : Math.Clamp(progress?.Percent ?? 0, 0, 100),
                    Height = 7,
                    Margin = new Thickness(0, 5, 12, 0)
                };
                System.Windows.Automation.AutomationProperties.SetAutomationId(bar, "KOMOO.DownloadProgress");
                details.Children.Add(bar);
            }
            DockPanel.SetDock(details, Dock.Left);
            layout.Children.Add(details);
            row.Child = layout;
            _items.Children.Add(row);
        }
        _status.Text = _queue.PersistenceError ?? $"{Text("count")}: {_queue.Items.Count}";
    }

    private string Text(string key) => (_language, key) switch
    {
        ("ar", "title") => "مدير التنزيلات",
        ("ar", "url") => "رابط التنزيل",
        ("ar", "fileName") => "اسم الملف (اختياري)",
        ("ar", "folder") => "مجلد الحفظ",
        ("ar", "browse") => "استعراض",
        ("ar", "chooseFolder") => "اختر مجلد التنزيلات",
        ("ar", "add") => "إضافة تنزيل",
        ("ar", "queue") => "قائمة التنزيلات",
        ("ar", "ready") => "جاهز للتنزيل",
        ("ar", "engineMissing") => "محرك aria2 غير موجود في هذه النسخة.",
        ("ar", "invalidUrl") => "أدخل رابط HTTP أو HTTPS صحيحًا.",
        ("ar", "added") => "تمت إضافة التنزيل.",
        ("ar", "addFailed") => "تعذرت إضافة التنزيل: ",
        ("ar", "pause") => "إيقاف مؤقت",
        ("ar", "resume") => "استئناف",
        ("ar", "remove") => "حذف من القائمة",
        ("ar", "count") => "عدد التنزيلات",
        ("ar", "connections") => "اتصالات",
        ("ar", "invalidSavedUrl") => "رابط محفوظ غير صالح",
        ("ar", "Queued") => "في الانتظار",
        ("ar", "Running") => "جارٍ التنزيل",
        ("ar", "Paused") => "متوقف مؤقتًا",
        ("ar", "Completed") => "مكتمل",
        ("ar", "Failed") => "فشل",
        ("ar", "FileExists") => "الملف موجود بالفعل",
        ("ar", "CannotResume") => "تعذر استئناف الملف الجزئي",
        ("ar", "NotFound") => "الرابط غير موجود",
        ("ar", "DiskFull") => "مساحة القرص غير كافية",
        ("ar", "DifferentSource") => "الملف الجزئي يخص رابطًا مختلفًا",
        ("ar", "Busy") => "الملف مستخدم في تنزيل آخر",
        ("ar", "EngineMissing") => "محرك التنزيل غير موجود",
        ("en", "title") => "Download Manager",
        ("en", "url") => "Download URL",
        ("en", "fileName") => "File name (optional)",
        ("en", "folder") => "Save folder",
        ("en", "browse") => "Browse",
        ("en", "chooseFolder") => "Choose download folder",
        ("en", "add") => "Add download",
        ("en", "queue") => "Download queue",
        ("en", "ready") => "Ready to download",
        ("en", "engineMissing") => "aria2 engine is missing from this build.",
        ("en", "invalidUrl") => "Enter a valid HTTP or HTTPS URL.",
        ("en", "added") => "Download added.",
        ("en", "addFailed") => "Could not add download: ",
        ("en", "pause") => "Pause",
        ("en", "resume") => "Resume",
        ("en", "remove") => "Remove",
        ("en", "count") => "Downloads",
        ("en", "connections") => "connections",
        ("en", "invalidSavedUrl") => "Invalid saved URL",
        ("en", "Queued") => "Queued",
        ("en", "Running") => "Downloading",
        ("en", "Paused") => "Paused",
        ("en", "Completed") => "Completed",
        ("en", "Failed") => "Failed",
        ("en", "FileExists") => "File already exists",
        ("en", "CannotResume") => "Partial file cannot be resumed",
        ("en", "NotFound") => "URL not found",
        ("en", "DiskFull") => "Not enough disk space",
        ("en", "DifferentSource") => "Partial file belongs to another URL",
        ("en", "Busy") => "File is used by another download",
        ("en", "EngineMissing") => "Download engine is missing",
        _ => key
    };
}
