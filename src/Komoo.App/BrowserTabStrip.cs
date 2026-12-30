using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Komoo.Core;

namespace Komoo.App;

/// <summary>
/// Lightweight browser tab strip. It only raises intent events; the window owns
/// WebView2 instances and persists changes through BrowserSessionManager.
/// </summary>
public sealed class BrowserTabStrip : UserControl
{
    private readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal };
    private readonly Button _newTab = new() { Content = "+", MinWidth = 34, Margin = new Thickness(3, 2, 3, 2) };

    public event Action? NewTabRequested;
    public event Action<Guid>? TabSelectionRequested;
    public event Action<Guid>? TabCloseRequested;
    public event Action<Guid, bool>? PinToggleRequested;
    public event Action<Guid, bool>? ProtectionToggleRequested;
    public event Action<Guid, bool>? MemorySaverToggleRequested;

    public BrowserTabStrip()
    {
        var scroller = new ScrollViewer
        {
            Content = _tabs,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            CanContentScroll = true
        };
        var root = new DockPanel();
        root.Children.Add(scroller);
        Content = root;
        Height = 42;
        MinHeight = 38;
        MaxHeight = 48;
        _newTab.ToolTip = "New tab";
        _newTab.Click += (_, _) => NewTabRequested?.Invoke();
    }

    /// <summary>Rebuilds the strip from persisted tab state without creating browser controls.</summary>
    public void Render(IReadOnlyList<BrowserTabState> tabs, Guid activeTabId, string language)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        var arabic = language == "ar";
        FlowDirection = arabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        _newTab.ToolTip = arabic ? "علامة تبويب جديدة" : "New tab";
        _tabs.Children.Clear();

        foreach (var tab in tabs)
        {
            var selected = tab.Id == activeTabId;
            var group = new DockPanel
            {
                LastChildFill = false,
                Margin = new Thickness(2, 1, 2, 1),
                Background = selected ? SystemColors.HighlightBrush : SystemColors.ControlLightBrush
            };

            var select = new Button
            {
                Content = (tab.IsSuspended ? "⏸ " : "")
                    + (string.IsNullOrWhiteSpace(tab.Title) ? (arabic ? "علامة جديدة" : "New tab") : tab.Title),
                Tag = tab.Id,
                MinWidth = 86,
                MaxWidth = 190,
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(1),
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Foreground = selected ? SystemColors.HighlightTextBrush : SystemColors.ControlTextBrush,
                ToolTip = tab.IsSuspended
                    ? (arabic ? "علامة معلّقة؛ ستستأنف عند فتحها مع الحفاظ على حالة الصفحة" : "Sleeping tab; page state resumes when selected")
                    : tab.Url
            };
            select.Click += (_, _) => TabSelectionRequested?.Invoke(tab.Id);
            group.Children.Add(select);

            var pin = SmallButton(tab.IsPinned ? "◆" : "◇", arabic ? "تثبيت علامة التبويب" : "Pin tab");
            pin.Click += (_, _) => PinToggleRequested?.Invoke(tab.Id, !tab.IsPinned);
            group.Children.Add(pin);

            var protect = SmallButton(tab.IsProtected ? "🔒" : "○", arabic ? "حماية علامة التبويب" : "Protect tab");
            protect.Click += (_, _) => ProtectionToggleRequested?.Invoke(tab.Id, !tab.IsProtected);
            group.Children.Add(protect);

            var close = SmallButton("×", arabic ? "إغلاق علامة التبويب" : "Close tab");
            close.Click += (_, _) => TabCloseRequested?.Invoke(tab.Id);
            group.Children.Add(close);

            var memory = SmallButton(tab.MemorySaverEnabled ? "M✓" : "M×",
                tab.MemorySaverEnabled
                    ? (arabic ? "توفير الذاكرة مفعّل لهذا التبويب" : "Memory Saver enabled for this tab")
                    : (arabic ? "توفير الذاكرة متوقف لهذا التبويب" : "Memory Saver disabled for this tab"));
            memory.Click += (_, _) => MemorySaverToggleRequested?.Invoke(tab.Id, !tab.MemorySaverEnabled);
            group.Children.Add(memory);

            _tabs.Children.Add(group);
        }
        // Keep + directly after the last tab, like a conventional browser tab strip.
        _tabs.Children.Add(_newTab);
    }

    private static Button SmallButton(string glyph, string tooltip) => new()
    {
        Content = glyph,
        Width = 26,
        MinWidth = 26,
        Padding = new Thickness(2),
        Margin = new Thickness(0, 1, 1, 1),
        BorderThickness = new Thickness(0),
        Background = Brushes.Transparent,
        ToolTip = tooltip
    };
}
