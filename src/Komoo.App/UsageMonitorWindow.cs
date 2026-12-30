using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Komoo.Core.Usage;

namespace Komoo.App;

public sealed class UsageMonitorWindow : Window
{
    private readonly UsageLedger _ledger;
    private readonly string _language;
    private readonly Action _clear;
    private readonly TextBlock _session = new();
    private readonly TextBlock _today = new();
    private readonly TextBlock _week = new();
    private readonly TextBlock _month = new();
    private readonly TextBlock _lifetime = new();
    private readonly TextBlock _sites = new() { TextWrapping = TextWrapping.Wrap };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    public UsageMonitorWindow(UsageLedger ledger, string language, Action clearHistory)
    {
        _ledger = ledger;
        _language = language == "ar" ? "ar" : "en";
        _clear = clearHistory;
        Title = Text("title");
        Width = 520;
        Height = 560;
        MinWidth = 420;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FlowDirection = _language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Background = (Brush)Application.Current.FindResource("Back");
        Foreground = (Brush)Application.Current.FindResource("Fore");
        System.Windows.Automation.AutomationProperties.SetAutomationId(this, "KOMOO.UsageMonitorWindow");

        var root = new DockPanel { Margin = new Thickness(18) };
        var note = new TextBlock
        {
            Text = Text("note"),
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.LightGray,
            Margin = new Thickness(0, 0, 0, 14)
        };
        DockPanel.SetDock(note, Dock.Top);
        root.Children.Add(note);

        var clear = new Button
        {
            Content = Text("clear"),
            HorizontalAlignment = HorizontalAlignment.Left,
            MinWidth = 110,
            Margin = new Thickness(0, 12, 0, 0)
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(clear, "KOMOO.ClearUsage");
        clear.Click += (_, _) =>
        {
            var answer = MessageBox.Show(this, Text("confirm"), "KOMOO",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes) return;
            _clear();
            Refresh();
        };
        DockPanel.SetDock(clear, Dock.Bottom);
        root.Children.Add(clear);

        var content = new StackPanel();
        AddMetric(content, "session", _session);
        AddMetric(content, "today", _today);
        AddMetric(content, "week", _week);
        AddMetric(content, "month", _month);
        AddMetric(content, "lifetime", _lifetime);
        content.Children.Add(new TextBlock
        {
            Text = Text("topSites"),
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 16, 0, 8)
        });
        content.Children.Add(_sites);
        root.Children.Add(new ScrollViewer
        {
            Content = content,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        });
        Content = root;

        _timer.Tick += (_, _) => Refresh();
        Loaded += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
        Refresh();
    }

    public void Refresh()
    {
        var now = DateTime.Now;
        _session.Text = Format(_ledger.SessionBytes);
        _today.Text = Format(_ledger.Total(1, now));
        _week.Text = Format(_ledger.Total(7, now));
        _month.Text = Format(_ledger.Total(30, now));
        _lifetime.Text = Format(_ledger.LifetimeTotal);
        var rows = _ledger.Sites(30, now).Take(10)
            .Select(site => site.Site + "    " + Format(site.Bytes));
        _sites.Text = string.Join(Environment.NewLine, rows);
        if (string.IsNullOrWhiteSpace(_sites.Text)) _sites.Text = Text("noSites");
    }

    private void AddMetric(Panel panel, string key, TextBlock value)
    {
        var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        value.HorizontalAlignment = HorizontalAlignment.Right;
        value.FontWeight = FontWeights.SemiBold;
        DockPanel.SetDock(value, Dock.Right);
        row.Children.Add(value);
        row.Children.Add(new TextBlock { Text = Text(key), Opacity = 0.8 });
        panel.Children.Add(row);
    }

    private string Text(string key) => (_language, key) switch
    {
        ("ar", "title") => "مراقب استهلاك الإنترنت",
        ("ar", "note") => "حجم البيانات المنقولة فعليًا عبر تبويبات KOMOO فقط. لا يشمل استهلاك باقي ويندوز أو التطبيقات، والقياس تقريبي مقارنة بحساب مزود الخدمة. يتم استبعاد الاستجابات من الكاش.",
        ("ar", "clear") => "مسح السجل",
        ("ar", "confirm") => "هل تريد مسح كل سجل الاستخدام؟",
        ("ar", "session") => "الجلسة الحالية",
        ("ar", "today") => "اليوم",
        ("ar", "week") => "آخر 7 أيام",
        ("ar", "month") => "آخر 30 يومًا",
        ("ar", "lifetime") => "إجمالي البيانات المسجل",
        ("ar", "topSites") => "أكثر المواقع استهلاكًا (30 يومًا)",
        ("ar", "noSites") => "لا توجد بيانات بعد.",
        ("en", "title") => "Network Usage Monitor",
        ("en", "note") => "Actual transferred data across KOMOO tabs only. It does not include Windows or other apps and may differ from ISP/router totals. Cached responses are excluded.",
        ("en", "clear") => "Clear history",
        ("en", "confirm") => "Clear all recorded usage history?",
        ("en", "session") => "Current session",
        ("en", "today") => "Today",
        ("en", "week") => "Last 7 days",
        ("en", "month") => "Last 30 days",
        ("en", "lifetime") => "Recorded total",
        ("en", "topSites") => "Top sites (last 30 days)",
        ("en", "noSites") => "No usage data yet.",
        _ => key
    };

    private static string Format(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = Math.Max(0, bytes);
        var index = 0;
        while (value >= 1024 && index < units.Length - 1) { value /= 1024; index++; }
        return index == 0 ? $"{value:0} {units[index]}" : $"{value:0.##} {units[index]}";
    }
}
