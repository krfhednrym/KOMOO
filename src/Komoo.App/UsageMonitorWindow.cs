using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Komoo.Core.Usage;

namespace Komoo.App;

public sealed class UsageMonitorWindow : Window
{
    private readonly NetworkUsageMonitor _monitor;
    private readonly string _language;
    private readonly TextBlock _session = ValueText("KOMOO.UsageSession");
    private readonly TextBlock _today = ValueText("KOMOO.UsageToday");
    private readonly TextBlock _week = ValueText("KOMOO.UsageWeek");
    private readonly TextBlock _month = ValueText("KOMOO.UsageMonth");
    private readonly TextBlock _lifetime = ValueText("KOMOO.UsageLifetime");
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Opacity = 0.75, Margin = new Thickness(0, 8, 0, 8) };
    private readonly StackPanel _sites = new() { Margin = new Thickness(0, 4, 0, 8) };
    private readonly DispatcherTimer _refreshTimer = new() { Interval = TimeSpan.FromSeconds(2) };

    public UsageMonitorWindow(NetworkUsageMonitor monitor, string language)
    {
        _monitor = monitor ?? throw new ArgumentNullException(nameof(monitor));
        _language = language;
        Title = language == "ar" ? "مراقبة استخدام الإنترنت" : "Usage Monitor";
        Width = 620;
        Height = 560;
        MinWidth = 500;
        MinHeight = 430;
        Background = (Brush)Application.Current.FindResource("Back");
        Foreground = (Brush)Application.Current.FindResource("Fore");
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        AutomationProperties.SetAutomationId(this, "KOMOO.UsageMonitorWindow");

        var root = new StackPanel { Margin = new Thickness(18) };
        root.Children.Add(new TextBlock
        {
            Text = language == "ar" ? "استهلاك البيانات داخل KOMOO" : "Data used inside KOMOO",
            FontSize = 20,
            FontWeight = FontWeights.SemiBold,
            Foreground = Foreground,
            Margin = new Thickness(0, 0, 0, 10)
        });

        var summary = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        summary.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        summary.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (var i = 0; i < 3; i++) summary.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        AddStat(summary, 0, 0, language == "ar" ? "الجلسة الحالية" : "This session", _session);
        AddStat(summary, 0, 1, language == "ar" ? "اليوم" : "Today", _today);
        AddStat(summary, 1, 0, language == "ar" ? "آخر 7 أيام" : "Last 7 days", _week);
        AddStat(summary, 1, 1, language == "ar" ? "آخر 30 يومًا" : "Last 30 days", _month);
        AddStat(summary, 2, 0, language == "ar" ? "الإجمالي الكلي" : "Lifetime total", _lifetime);
        Grid.SetColumnSpan(summary.Children[summary.Children.Count - 1], 2);
        root.Children.Add(summary);

        root.Children.Add(new TextBlock
        {
            Text = language == "ar" ? "أكثر المواقع استهلاكًا — آخر 30 يومًا" : "Top sites — last 30 days",
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = Foreground,
            Margin = new Thickness(0, 4, 0, 4)
        });
        var sitesScroll = new ScrollViewer
        {
            Content = _sites,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = 210
        };
        AutomationProperties.SetAutomationId(sitesScroll, "KOMOO.UsageSites");
        root.Children.Add(sitesScroll);

        _status.Text = language == "ar"
            ? "يحسب البيانات التي نقلها KOMOO فقط. يستبعد التخزين المؤقت وخدمة العامل؛ ولا يمثل استهلاك ويندوز بالكامل."
            : "Counts bytes transferred by KOMOO only. Cache and service-worker responses are excluded; this is not OS-wide usage.";
        AutomationProperties.SetAutomationId(_status, "KOMOO.UsageStatus");
        root.Children.Add(_status);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var clear = new Button
        {
            Content = language == "ar" ? "مسح سجل الاستخدام" : "Clear usage history",
            Margin = new Thickness(4),
            MinWidth = 140
        };
        AutomationProperties.SetAutomationId(clear, "KOMOO.UsageClearButton");
        clear.Click += (_, _) => ClearHistory();
        var close = new Button
        {
            Content = language == "ar" ? "إغلاق" : "Close",
            Margin = new Thickness(4),
            MinWidth = 90,
            IsCancel = true
        };
        actions.Children.Add(clear);
        actions.Children.Add(close);
        root.Children.Add(actions);
        Content = root;

        _refreshTimer.Tick += (_, _) => RefreshValues();
        Loaded += (_, _) => { RefreshValues(); _refreshTimer.Start(); };
        Closed += (_, _) => _refreshTimer.Stop();
    }

    private void ClearHistory()
    {
        var prompt = _language == "ar"
            ? "هل تريد مسح سجل استهلاك البيانات بالكامل؟ لا يمكن التراجع عن ذلك."
            : "Clear all saved usage history? This cannot be undone.";
        if (MessageBox.Show(this, prompt, "KOMOO", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        if (!_monitor.Clear())
        {
            MessageBox.Show(this,
                _language == "ar" ? "تعذر حفظ عملية المسح. تحقق من صلاحية الكتابة في مجلد البيانات." : "Could not save the cleared history. Check write access to the data folder.",
                "KOMOO", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        RefreshValues();
    }

    private void RefreshValues()
    {
        var ledger = _monitor.Ledger;
        var now = DateTime.Now;
        _session.Text = FormatBytes(ledger.SessionBytes);
        _today.Text = FormatBytes(ledger.Total(1, now));
        _week.Text = FormatBytes(ledger.Total(7, now));
        _month.Text = FormatBytes(ledger.Total(30, now));
        _lifetime.Text = FormatBytes(ledger.LifetimeTotal);

        _sites.Children.Clear();
        var sites = ledger.Sites(30, now).Take(10).ToArray();
        if (sites.Length == 0)
        {
            _sites.Children.Add(new TextBlock
            {
                Text = _language == "ar" ? "لا توجد بيانات بعد." : "No network usage recorded yet.",
                Foreground = Foreground,
                Opacity = 0.7,
                Margin = new Thickness(4, 8, 4, 8)
            });
        }
        else
        {
            foreach (var site in sites)
            {
                var row = new Grid { Margin = new Thickness(4, 3, 4, 3) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var host = new TextBlock { Text = site.Site, Foreground = Foreground, TextTrimming = TextTrimming.CharacterEllipsis };
                AutomationProperties.SetAutomationId(host, "KOMOO.UsageSiteHost");
                var bytes = new TextBlock { Text = FormatBytes(site.Bytes), Foreground = (Brush)Application.Current.FindResource("Accent"), Margin = new Thickness(12, 0, 0, 0) };
                Grid.SetColumn(bytes, 1);
                row.Children.Add(host);
                row.Children.Add(bytes);
                AutomationProperties.SetAutomationId(row, "KOMOO.UsageSiteRow");
                _sites.Children.Add(row);
            }
        }

        if (!ledger.CanSave)
            _status.Text = _language == "ar"
                ? "تحذير: ملف سجل الاستخدام غير قابل للكتابة؛ الأرقام الحالية مؤقتة."
                : "Warning: usage history cannot be written; current totals are in memory only.";
    }

    private static void AddStat(Grid grid, int row, int column, string label, TextBlock value)
    {
        var card = new Border
        {
            Background = (Brush)Application.Current.FindResource("Surface"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(3)
        };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = label,
            Foreground = (Brush)Application.Current.FindResource("Fore"),
            Opacity = 0.7,
            Margin = new Thickness(0, 0, 0, 5)
        });
        stack.Children.Add(value);
        card.Child = stack;
        Grid.SetRow(card, row);
        Grid.SetColumn(card, column);
        grid.Children.Add(card);
    }

    private static TextBlock ValueText(string id)
    {
        var value = new TextBlock
        {
            Text = "0 B",
            FontSize = 19,
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)Application.Current.FindResource("Accent")
        };
        AutomationProperties.SetAutomationId(value, id);
        return value;
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes:N0} B";
        var value = (double)bytes;
        string[] units = ["KB", "MB", "GB", "TB"];
        var index = -1;
        do { value /= 1024; index++; } while (value >= 1024 && index < units.Length - 1);
        return $"{value:N1} {units[index]}";
    }
}
