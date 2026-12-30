using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Komoo.Core;
using Komoo.Core.Downloads;
using Komoo.Core.Usage;
using Komoo.Core.Updates;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Win32;
using Velopack;
using Velopack.Sources;

namespace Komoo.App;

public sealed class MainWindow : Window
{
    private const string Repository = "https://github.com/krfhednrym/KOMOO";

    private readonly SettingsStore _store = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KOMOO", "settings.json"));
    private readonly AppSettings _settings;
    private readonly Grid _webHost = new();
    private readonly BrowserTabStrip _tabStrip = new();
    private readonly Dictionary<Guid, WebView2> _webViews = [];
    private readonly Dictionary<Guid, WebView2UsageAdapter> _usageAdapters = [];
    private readonly Button _usage = new();
    private readonly DispatcherTimer _usageSaveTimer = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly UsageLedger _usageLedger;
    private readonly NetworkUsageTracker _usageTracker;
    private UsageMonitorWindow? _usageMonitorWindow;
    private BrowserSessionManager? _browserSession;
    private CoreWebView2Environment? _webEnvironment;
    private Guid _activeTabId;
    private readonly TextBox _address = new() { FlowDirection = FlowDirection.LeftToRight };
    private readonly Button _fullscreenExit = new() { Content = "✕", Width = 38, Height = 34, Margin = new Thickness(8), Visibility = Visibility.Collapsed };
    private readonly Button _back = new() { Content = "◀" }, _forward = new() { Content = "▶" },
        _reload = new() { Content = "⟳" }, _home = new(), _go = new() { Content = "➜" }, _bookmarks = new() { Content = "★" }, _history = new() { Content = "◷" }, _shortcuts = new() { Content = "＋★" },
        _fullscreenTaskbar = new() { Content = "▣" }, _fullscreenImmersive = new() { Content = "⛶" },
        _update = new(), _data = new(), _language = new(), _cancelMove = new(), _memorySaver = new(), _downloads = new(),
        _kickTools = new() { Content = "K+" }, _kickMonitor = new() { Content = "🎁" };
    private readonly string _dataFolder;
    private readonly bool _usingFallback, _moveFailed;
    private bool _showingHome;
    private StackPanel? _toolbar;
    private FullscreenMode _fullscreenMode;
    private WindowStyle _savedWindowStyle;
    private ResizeMode _savedResizeMode;
    private WindowState _savedWindowState;
    private Rect _savedBounds;
    private readonly DispatcherTimer _fullscreenHoverTimer = new() { Interval = TimeSpan.FromMilliseconds(70) };
    private readonly DispatcherTimer _memorySaverTimer = new() { Interval = TimeSpan.FromMinutes(2) };
    private readonly Dictionary<Guid, HashSet<CoreWebView2DownloadOperation>> _activeDownloads = [];
    private bool _memorySaverRunning;
    private UpdateManager? _pendingCoreUpdateManager;
    private UpdateInfo? _pendingCoreUpdate;
    private WebView2ExtensionRuntimeHandler? _adblockRuntimeHandler;
    private WebView2ExtensionRuntimeHandler? _kickToolsRuntimeHandler;
    private readonly SemaphoreSlim _kickToolsGate = new(1, 1);
    private bool _kickToolsReady;
    private bool _toolbarRevealRequested;
    private bool _pageFullscreenOwnsMode;
    private DownloadManagerWindow? _downloadManagerWindow;
    private readonly KickPlaybackMemory _kickPlaybackMemory;

    public MainWindow()
    {
        _settings = _store.Load();

        var local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KOMOO-Data");
        var preferred = DriveInfo.GetDrives().Any(d => d.Name == @"D:\" && d.DriveType == DriveType.Fixed && d.IsReady)
            ? @"D:\KOMOO-Data" : local;
        (_dataFolder, _usingFallback, _moveFailed) = DataFolder.Resolve(_store, _settings, preferred, local);
        _kickPlaybackMemory = new KickPlaybackMemory(_dataFolder);
        _kickPlaybackMemory.Diagnostic += message => WriteUpdateDiagnostic("Kick Monitor: " + message);
        _usageLedger = new UsageLedger(Path.Combine(_dataFolder, "usage", "usage.json"));
        _usageTracker = new NetworkUsageTracker(_usageLedger);

        Title = "KOMOO " + (typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "");
        Width = 1200; Height = 760; MinWidth = 700; MinHeight = 450;
        Background = (Brush)Application.Current.FindResource("Back");

        var bar = new DockPanel { Margin = new Thickness(6) };
        foreach (var button in new[] { _back, _forward, _reload, _home, _bookmarks, _history, _shortcuts, _downloads, _usage, _kickTools, _kickMonitor, _memorySaver, _fullscreenTaskbar, _fullscreenImmersive })
        {
            DockPanel.SetDock(button, Dock.Left);
            bar.Children.Add(button);
        }
        foreach (var button in new[] { _language, _data, _update, _cancelMove })
        {
            DockPanel.SetDock(button, Dock.Right);
            bar.Children.Add(button);
        }
        var addressPanel = new DockPanel { LastChildFill = true, Margin = new Thickness(4, 0, 4, 0) };
        DockPanel.SetDock(_go, Dock.Right);
        addressPanel.Children.Add(_go);
        addressPanel.Children.Add(_address);
        bar.Children.Add(addressPanel);

        // Treat the navigation bar and tab strip as one chrome surface so both hide
        // together in fullscreen and slide down together at the top edge.
        _toolbar = new StackPanel();
        _toolbar.RenderTransform = new TranslateTransform();
        _toolbar.Children.Add(bar);
        _toolbar.Children.Add(_tabStrip);
        _fullscreenHoverTimer.Tick += (_, _) => UpdateFullscreenToolbarReveal();
        _memorySaverTimer.Tick += async (_, _) => await RunMemorySaverAsync();
        _usageSaveTimer.Tick += (_, _) =>
        {
            _usageSaveTimer.Stop();
            if (!_usageLedger.Save()) WriteUpdateDiagnostic("Usage ledger could not be saved; previous totals were preserved.");
        };

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(_toolbar, 0);
        Grid.SetRow(_webHost, 1);
        root.Children.Add(_toolbar);
        root.Children.Add(_webHost);
        _fullscreenExit.HorizontalAlignment = HorizontalAlignment.Right;
        _fullscreenExit.VerticalAlignment = VerticalAlignment.Top;
        _fullscreenExit.ToolTip = _settings.Language == "ar" ? "الخروج من ملء الشاشة" : "Exit fullscreen";
        _fullscreenExit.Click += (_, _) => SetFullscreenMode(FullscreenMode.Normal);
        Grid.SetRowSpan(_fullscreenExit, 2);
        Panel.SetZIndex(_fullscreenExit, 10);
        root.Children.Add(_fullscreenExit);
        Content = root;

        StateChanged += (_, _) => CaptureNormalBounds();
        LocationChanged += (_, _) => CaptureNormalBounds();
        SizeChanged += (_, _) => CaptureNormalBounds();

        _back.Click += (_, _) => { if (ActiveWeb?.CoreWebView2 is not null) ActiveWeb.GoBack(); };
        _forward.Click += (_, _) => { if (ActiveWeb?.CoreWebView2 is not null) ActiveWeb.GoForward(); };
        _reload.Click += (_, _) => ActiveWeb?.CoreWebView2?.Reload();
        _home.Click += (_, _) => NavigateHome();
        _bookmarks.Click += (_, _) => ShowBookmarksManager();
        _shortcuts.Click += (_, _) => ShowShortcutManager();
        _history.Click += (_, _) => ShowHistoryDialog();
        _downloads.Click += (_, _) => ShowDownloadManager();
        _usage.Click += (_, _) => ShowUsageMonitor();
        _kickTools.Click += async (_, _) => await ToggleKickToolsAsync();
        _kickMonitor.Click += (_, _) =>
        {
            _settings.KickMonitorEnabled = !_settings.KickMonitorEnabled;
            _store.Save(_settings);
            ApplyLanguage();
            UpdateKickMonitorForTabs();
        };
        _memorySaver.Click += (_, _) =>
        {
            _settings.MemorySaverEnabled = !_settings.MemorySaverEnabled;
            _store.Save(_settings);
            ApplyLanguage();
            if (_settings.MemorySaverEnabled) _memorySaverTimer.Start();
            else
            {
                _memorySaverTimer.Stop();
                ResumeSuspendedTabs();
            }
        };
        _tabStrip.NewTabRequested += () => _ = OpenTabAsync();
        _tabStrip.TabSelectionRequested += id => _ = SelectTabAsync(id);
        _tabStrip.TabCloseRequested += id => _ = CloseTabAsync(id);
        _tabStrip.PinToggleRequested += (id, pinned) =>
        {
            if (_browserSession?.SetPinned(id, pinned) == true) RenderTabs();
        };
        _tabStrip.ProtectionToggleRequested += (id, protect) =>
        {
            if (_browserSession?.SetProtected(id, protect) == true) RenderTabs();
        };
        _tabStrip.MemorySaverToggleRequested += (id, enabled) =>
        {
            if (_browserSession?.SetMemorySaverEnabled(id, enabled) != true) return;
            if (!enabled && _browserSession.State.Tabs.FirstOrDefault(tab => tab.Id == id)?.IsSuspended == true
                && _webViews.TryGetValue(id, out var web))
            {
                try { web.CoreWebView2?.Resume(); } catch (Exception) { }
                _browserSession.SetSuspended(id, false);
            }
            RenderTabs();
        };
        _fullscreenTaskbar.Click += (_, _) => SetFullscreenMode(
            _fullscreenMode == FullscreenMode.AppOnly ? FullscreenMode.Normal : FullscreenMode.AppOnly);
        _fullscreenImmersive.Click += (_, _) => SetFullscreenMode(
            _fullscreenMode == FullscreenMode.Immersive ? FullscreenMode.Normal : FullscreenMode.Immersive);
        PreviewKeyDown += HandleFullscreenKey;
        _go.ToolTip = "Go";
        _go.Click += (_, _) => NavigateAddress();
        _address.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                NavigateAddress();
            }
        };
        _address.PreviewMouseLeftButtonDown += (_, e) =>
        {
            var click = e.GetPosition(_address);
            var textEnd = _address.GetRectFromCharacterIndex(_address.Text.Length, true);
            if (!_address.IsKeyboardFocusWithin || (_address.Text.Length > 0 && click.X > textEnd.Right))
            {
                e.Handled = true;
                _address.Focus();
                _address.SelectAll();
            }
        };
        _language.Click += (_, _) =>
        {
            _settings.Language = _settings.Language == "ar" ? "en" : "ar";
            _store.Save(_settings);
            ApplyLanguage();
            if (_showingHome) NavigateHome();
        };
        _data.Click += (_, _) => ChooseDataFolder();
        _cancelMove.Click += (_, _) =>
        {
            if (!DataFolder.CancelPendingMove(_store, _settings)) return;
            _cancelMove.Visibility = Visibility.Collapsed;
            MessageBox.Show(this, T("moveCanceled"), "KOMOO");
        };
        _update.Click += async (_, _) =>
        {
            WriteUpdateDiagnostic("Toolbar Update click received.");
            try
            {
                await UpdateAsync();
                WriteUpdateDiagnostic("Toolbar Update dialog closed.");
            }
            catch (Exception e)
            {
                WriteUpdateDiagnostic($"Toolbar Update handler failed: {e}");
                MessageBox.Show(this, e.Message, "KOMOO");
            }
        };

        ApplyLanguage();
        SourceInitialized += (_, _) => UseDarkTitleBar();
        Loaded += async (_, _) => await StartAsync();
        Closed += (_, _) =>
        {
            _fullscreenHoverTimer.Stop();
            _memorySaverTimer.Stop();
            _usageSaveTimer.Stop();
            if (!_usageLedger.Save()) WriteUpdateDiagnostic("Usage ledger could not be saved during shutdown.");
            foreach (var adapter in _usageAdapters.Values.ToArray()) adapter.Dispose();
            _usageAdapters.Clear();
            foreach (var view in _webViews.Values.ToArray())
            {
                try { view.Dispose(); } catch (Exception) { }
            }
            _webViews.Clear();
        };
    }

    private void ShowUsageMonitor()
    {
        if (_usageMonitorWindow is { IsVisible: true } existing)
        {
            if (existing.WindowState == WindowState.Minimized) existing.WindowState = WindowState.Normal;
            existing.Refresh();
            existing.Activate();
            return;
        }

        var window = new UsageMonitorWindow(_usageLedger, _settings.Language, () =>
        {
            _usageLedger.Clear();
            if (!_usageLedger.Save()) WriteUpdateDiagnostic("Usage ledger clear could not be saved.");
        }) { Owner = this };
        _usageMonitorWindow = window;
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_usageMonitorWindow, window)) _usageMonitorWindow = null;
        };
        window.Show();
    }

    private void ShowDownloadManager()
    {
        if (_downloadManagerWindow is { IsVisible: true } existing)
        {
            if (existing.WindowState == WindowState.Minimized) existing.WindowState = WindowState.Normal;
            existing.Activate();
            return;
        }

        var window = new DownloadManagerWindow(_dataFolder, _settings.Language) { Owner = this };
        _downloadManagerWindow = window;
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_downloadManagerWindow, window)) _downloadManagerWindow = null;
        };
        window.Show();
    }

    private string T(string key) => Texts.Get(key, _settings.Language);

    private void ApplyLanguage()
    {
        FlowDirection = _settings.Language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        _back.ToolTip = T("back");
        _forward.ToolTip = T("forward");
        _reload.ToolTip = T("reload");
        _home.Content = "⌂";
        _home.ToolTip = T("home");
        _fullscreenTaskbar.ToolTip = T("fullscreenTaskbar");
        _fullscreenImmersive.ToolTip = T("fullscreenImmersive");
        _go.ToolTip = _settings.Language == "ar" ? "انتقال" : "Go";
        _update.Content = T("update");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_update, "KOMOO.UpdateButton");
        _data.Content = T("data");
        _data.ToolTip = _dataFolder;
        _cancelMove.Content = T("cancelMove");
        _cancelMove.Visibility = string.IsNullOrWhiteSpace(_settings.PendingDataFolder)
            ? Visibility.Collapsed : Visibility.Visible;
        _bookmarks.ToolTip = T("bookmarks");
        _history.ToolTip = T("history");
        _shortcuts.ToolTip = _settings.Language == "ar" ? "إدارة اختصارات الرئيسية" : "Manage home shortcuts";
        _downloads.Content = "⇩";
        _downloads.ToolTip = _settings.Language == "ar" ? "مدير التنزيلات" : "Download manager";
        System.Windows.Automation.AutomationProperties.SetAutomationId(_downloads, "KOMOO.DownloadManagerButton");
        _usage.Content = "◴";
        _usage.ToolTip = _settings.Language == "ar" ? "مراقب استهلاك الإنترنت" : "Network usage";
        System.Windows.Automation.AutomationProperties.SetAutomationId(_usage, "KOMOO.UsageMonitorButton");
        _kickTools.Content = _kickToolsReady ? "K+✓" : _settings.KickEnhancerEnabled ? "K+!" : "K+×";
        var kickToolsStatus = _kickToolsReady
            ? (_settings.Language == "ar" ? "مفعّل" : "Enabled")
            : _settings.KickEnhancerEnabled
                ? (_settings.Language == "ar" ? "تعذر التحميل" : "Unavailable")
                : (_settings.Language == "ar" ? "متوقف" : "Disabled");
        _kickTools.ToolTip = (_settings.Language == "ar" ? "أدوات Kick: " : "Kick Tools: ") + kickToolsStatus;
        System.Windows.Automation.AutomationProperties.SetAutomationId(_kickTools, "KOMOO.KickToolsButton");
        System.Windows.Automation.AutomationProperties.SetHelpText(_kickTools, kickToolsStatus);
        _kickMonitor.Content = _settings.KickMonitorEnabled ? "🎁✓" : "🎁×";
        _kickMonitor.ToolTip = _settings.KickMonitorEnabled
            ? (_settings.Language == "ar" ? "مراقب مكافآت Kick: يعمل" : "Kick Monitor: on")
            : (_settings.Language == "ar" ? "مراقب مكافآت Kick: متوقف" : "Kick Monitor: off");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_kickMonitor, "KOMOO.KickMonitorButton");
        _memorySaver.Content = _settings.MemorySaverEnabled ? "M✓" : "M×";
        _memorySaver.ToolTip = _settings.MemorySaverEnabled ? T("memorySaverOn") : T("memorySaverOff");
        RenderTabs();
        _language.Content = T("language");
    }

    private WebView2? ActiveWeb => _webViews.TryGetValue(_activeTabId, out var web) ? web : null;

    // Only the selected Kick tab may surface reward dialogs. Background tabs keep
    // their playback-memory bridge but never pop UI over another active page.
    private void UpdateKickMonitorForTabs()
    {
        foreach (var pair in _webViews)
        {
            if (pair.Value.CoreWebView2 is { } core)
                _kickPlaybackMemory.SetMonitorEnabled(core,
                    _settings.KickMonitorEnabled && pair.Key == _activeTabId);
        }
    }

    private void NavigateAddress()
    {
        var core = ActiveWeb?.CoreWebView2;
        if (core is null) return;
        var target = AddressInput.Resolve(_address.Text);
        _showingHome = false;
        core.Navigate(target.AbsoluteUri);
    }

    private void NavigateHome()
    {
        var web = ActiveWeb;
        if (web is null) return;
        _showingHome = true;
        _address.Text = "";
        web.NavigateToString(HomePage.Build(_settings.Language, Path.Combine(_dataFolder, "components"), _settings.HomeShortcuts, _settings.HomeShortcutsCustomized));
        _browserSession?.UpdateTab(_activeTabId, "about:blank", T("home"));
        RenderTabs();
    }

    private async Task StartAsync()
    {
        if (_moveFailed)
            MessageBox.Show(this,
                T("moveFailed") + "\n" + _settings.LastFailedDataFolder + "\n" + _settings.LastDataFolderMoveError,
                "KOMOO");
        if (_usingFallback) MessageBox.Show(this, T("fallback") + "\n" + _dataFolder, "KOMOO");
        try
        {
            var environmentOptions = new CoreWebView2EnvironmentOptions
            {
                AreBrowserExtensionsEnabled = true
            };
            _webEnvironment = await CoreWebView2Environment.CreateAsync(
                null, Path.Combine(_dataFolder, "browser"), environmentOptions);
        }
        catch (Exception e)
        {
            MessageBox.Show(this, T("noWebView") + "\n\n" + e.Message, "KOMOO");
            return;
        }

        try
        {
            _browserSession = new BrowserSessionManager(
                new BrowserStateStore(Path.Combine(_dataFolder, "browser-session.json")));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, T("browserStateReadFailed") + "\n\n" + e.Message, "KOMOO");
            // Keep the unreadable original untouched; continue with a separate recovery file.
            _browserSession = new BrowserSessionManager(
                new BrowserStateStore(Path.Combine(_dataFolder, "browser-session-recovery.json")));
        }

        RenderTabs();
        var state = _browserSession.State;
        var active = state.Tabs[Math.Clamp(state.ActiveTabIndex, 0, state.Tabs.Count - 1)];
        await ActivateTabAsync(active.Id);
        if (_settings.MemorySaverEnabled) _memorySaverTimer.Start();
    }

    private async Task ActivateTabAsync(Guid tabId)
    {
        if (_browserSession is null || _webEnvironment is null) return;
        var tab = _browserSession.State.Tabs.FirstOrDefault(item => item.Id == tabId);
        if (tab is null || !_browserSession.SelectTab(tabId)) return;

        _activeTabId = tabId;
        if (tab.IsSuspended)
        {
            try { _browserSession.SetSuspended(tabId, false); }
            catch (Exception e) { WriteUpdateDiagnostic($"Could not clear sleeping marker for tab {tabId}: {e.Message}"); }
        }
        foreach (var view in _webViews.Values) view.Visibility = Visibility.Collapsed;

        if (!_webViews.TryGetValue(tabId, out var web))
        {
            web = new WebView2 { FlowDirection = FlowDirection.LeftToRight, Visibility = Visibility.Collapsed };
            _webViews.Add(tabId, web);
            _webHost.Children.Add(web);
            try
            {
                await web.EnsureCoreWebView2Async(_webEnvironment);
                await EnsureAdblockRuntimeHandlerAsync(web.CoreWebView2.Profile);
                await EnsureKickToolsRuntimeHandlerAsync(web.CoreWebView2.Profile);
                await ConfigureWebViewAsync(web, tab);
                if (string.Equals(tab.Url, "about:blank", StringComparison.OrdinalIgnoreCase))
                    web.NavigateToString(HomePage.Build(_settings.Language, Path.Combine(_dataFolder, "components"), _settings.HomeShortcuts, _settings.HomeShortcutsCustomized));
                else
                    web.CoreWebView2.Navigate(tab.Url);
            }
            catch (Exception e)
            {
                _webViews.Remove(tabId);
                _webHost.Children.Remove(web);
                MessageBox.Show(this, T("noWebView") + "\n\n" + e.Message, "KOMOO");
                return;
            }
        }

        web.Visibility = Visibility.Visible;
        if (web.CoreWebView2?.IsSuspended == true)
            web.CoreWebView2.Resume();
        UpdateKickMonitorForTabs();
        _showingHome = string.Equals(tab.Url, "about:blank", StringComparison.OrdinalIgnoreCase);
        _address.Text = _showingHome ? "" : tab.Url;
        var core = web.CoreWebView2;
        _back.IsEnabled = core?.CanGoBack == true;
        _forward.IsEnabled = core?.CanGoForward == true;
        RenderTabs();
    }

    private async Task EnsureAdblockRuntimeHandlerAsync(CoreWebView2Profile profile)
    {
        if (_adblockRuntimeHandler is not null) return;

        var handler = new WebView2ExtensionRuntimeHandler(profile, "adblock", "uBlock Origin Lite");
        try
        {
            ComponentRuntimeRegistry.Register(handler);
            _adblockRuntimeHandler = handler;
            var componentsRoot = Path.Combine(_dataFolder, "components");
            var state = ComponentUpdateManager.GetComponentState(componentsRoot, "adblock");
            var activeDirectory = state.Enabled
                ? ComponentUpdateManager.GetActiveComponentDirectory(componentsRoot, "adblock")
                : null;
            await handler.ApplyAsync(activeDirectory is not null, activeDirectory);
        }
        catch (Exception e)
        {
            ComponentRuntimeRegistry.Unregister("adblock", handler);
            _adblockRuntimeHandler = null;
            WriteUpdateDiagnostic($"WebView2 adblock runtime adapter could not initialize: {e.Message}");
        }
    }

    private async Task EnsureKickToolsRuntimeHandlerAsync(CoreWebView2Profile profile)
    {
        await _kickToolsGate.WaitAsync();
        try
        {
            if (_kickToolsRuntimeHandler is not null) return;
            var directory = Path.Combine(AppContext.BaseDirectory, "tools", "kick-tools");
            if (_settings.KickEnhancerEnabled && !Directory.Exists(directory))
                throw new DirectoryNotFoundException("Bundled KOMOO Kick Tools extension directory is missing.");
            var handler = new WebView2ExtensionRuntimeHandler(profile, "kick-tools", "KOMOO Kick Tools",
                ReadKickToolsActiveDirectory());
            await handler.ApplyAsync(_settings.KickEnhancerEnabled,
                _settings.KickEnhancerEnabled ? directory : null);
            _kickToolsRuntimeHandler = handler;
            if (Directory.Exists(directory)) SaveKickToolsActiveDirectory(directory);
            _kickToolsReady = _settings.KickEnhancerEnabled;
            ApplyLanguage();
        }
        catch (Exception e)
        {
            _kickToolsReady = false;
            WriteUpdateDiagnostic($"KOMOO Kick Tools could not initialize: {e.Message}");
            ApplyLanguage();
        }
        finally { _kickToolsGate.Release(); }
    }

    private string? ReadKickToolsActiveDirectory()
    {
        try
        {
            var path = Path.Combine(_dataFolder, "kick-tools", "active-directory.txt");
            return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            WriteUpdateDiagnostic($"Could not read Kick Tools component path state: {e.Message}");
            return null;
        }
    }

    private void SaveKickToolsActiveDirectory(string directory)
    {
        try
        {
            var path = Path.Combine(_dataFolder, "kick-tools", "active-directory.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, Path.GetFullPath(directory));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            WriteUpdateDiagnostic($"Could not persist Kick Tools component path state: {e.Message}");
        }
    }

    private async Task ToggleKickToolsAsync()
    {
        var targetEnabled = _settings.KickEnhancerEnabled && !_kickToolsReady
            ? true : !_settings.KickEnhancerEnabled;
        var previous = _settings.KickEnhancerEnabled;
        var core = ActiveWeb?.CoreWebView2;
        if (_kickToolsRuntimeHandler is null && core is null)
        {
            _settings.KickEnhancerEnabled = targetEnabled;
            _store.Save(_settings);
            _kickToolsReady = false;
            ApplyLanguage();
            return;
        }

        await _kickToolsGate.WaitAsync();
        try
        {
            var profile = _kickToolsRuntimeHandler is null ? core!.Profile : null;
            var directory = Path.Combine(AppContext.BaseDirectory, "tools", "kick-tools");
            if (targetEnabled && !Directory.Exists(directory))
                throw new DirectoryNotFoundException("Bundled KOMOO Kick Tools extension directory is missing.");
            _kickToolsRuntimeHandler ??= new WebView2ExtensionRuntimeHandler(profile!, "kick-tools", "KOMOO Kick Tools",
                ReadKickToolsActiveDirectory());
            await _kickToolsRuntimeHandler.ApplyAsync(targetEnabled, targetEnabled ? directory : null);
            if (targetEnabled) SaveKickToolsActiveDirectory(directory);
            _settings.KickEnhancerEnabled = targetEnabled;
            _kickToolsReady = targetEnabled;
            _store.Save(_settings);
            ApplyLanguage();
            if (core is not null && Uri.TryCreate(core.Source, UriKind.Absolute, out var activeUri)
                && (activeUri.Host.Equals("kick.com", StringComparison.OrdinalIgnoreCase)
                    || activeUri.Host.EndsWith(".kick.com", StringComparison.OrdinalIgnoreCase)))
                core.Reload();
        }
        catch (Exception e)
        {
            _settings.KickEnhancerEnabled = previous;
            _kickToolsReady = false;
            _store.Save(_settings);
            ApplyLanguage();
            WriteUpdateDiagnostic($"KOMOO Kick Tools toggle failed: {e.Message}");
            MessageBox.Show(this, _settings.Language == "ar"
                ? "تعذر تشغيل أدوات Kick. راجع سجل الأخطاء."
                : "KOMOO Kick Tools could not be applied. Check the diagnostic log.",
                "KOMOO", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { _kickToolsGate.Release(); }
    }

    private async Task ConfigureWebViewAsync(WebView2 web, BrowserTabState tab)
    {
        var core = web.CoreWebView2;
        await _kickPlaybackMemory.InstallAsync(core);
        var usageAdapter = new WebView2UsageAdapter(core, Dispatcher, tab.Id, _usageTracker, () =>
        {
            if (!_usageSaveTimer.IsEnabled) _usageSaveTimer.Start();
        });
        try
        {
            await usageAdapter.AttachAsync();
            _usageAdapters[tab.Id] = usageAdapter;
        }
        catch (Exception e)
        {
            usageAdapter.Dispose();
            WriteUpdateDiagnostic($"Usage monitor could not attach to tab {tab.Id}: {e.Message}");
        }
        core.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Dark;
        core.ContainsFullScreenElementChanged += (_, _) =>
        {
            if (core.ContainsFullScreenElement)
            {
                _pageFullscreenOwnsMode = _fullscreenMode == FullscreenMode.Normal;
                if (_pageFullscreenOwnsMode) SetFullscreenMode(FullscreenMode.AppOnly);
            }
            else
            {
                if (_pageFullscreenOwnsMode && _fullscreenMode == FullscreenMode.AppOnly)
                    SetFullscreenMode(FullscreenMode.Normal);
                _pageFullscreenOwnsMode = false;
            }
        };
        core.SourceChanged += (_, _) =>
        {
            if (_activeTabId == tab.Id && !_showingHome && !string.IsNullOrWhiteSpace(core.Source))
                _address.Text = core.Source;
            if (!string.Equals(core.Source, "about:blank", StringComparison.OrdinalIgnoreCase))
                _browserSession?.UpdateTabSnapshot(tab.Id, core.Source, core.DocumentTitle);
        };
        core.HistoryChanged += (_, _) =>
        {
            if (_activeTabId != tab.Id) return;
            _back.IsEnabled = core.CanGoBack;
            _forward.IsEnabled = core.CanGoForward;
        };
        core.NavigationStarting += (_, e) =>
        {
            if (_activeTabId == tab.Id && Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) && uri.Scheme != "about")
                _showingHome = false;
        };
        core.NavigationCompleted += (_, e) =>
        {
            if (!e.IsSuccess) return;
            _kickPlaybackMemory.SetMonitorEnabled(core,
                _settings.KickMonitorEnabled && _activeTabId == tab.Id);
            var url = core.Source;
            var title = string.IsNullOrWhiteSpace(core.DocumentTitle) ? url : core.DocumentTitle;
            if (string.Equals(url, "about:blank", StringComparison.OrdinalIgnoreCase))
                _browserSession?.UpdateTab(tab.Id, "about:blank", T("home"));
            else if (Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                _browserSession?.UpdateTab(tab.Id, url, title);
                _browserSession?.RecordVisit(url, title);
            }

            if (_activeTabId == tab.Id)
            {
                _showingHome = string.Equals(url, "about:blank", StringComparison.OrdinalIgnoreCase);
                _address.Text = _showingHome ? "" : url;
            }
            RenderTabs();
        };
        core.DocumentTitleChanged += (_, _) =>
        {
            if (string.Equals(core.Source, "about:blank", StringComparison.OrdinalIgnoreCase)) return;
            _browserSession?.UpdateTab(tab.Id, core.Source, core.DocumentTitle);
            RenderTabs();
        };
        core.DownloadStarting += (_, e) => TrackDownload(tab.Id, e.DownloadOperation);
    }

    private void RenderTabs()
    {
        if (_browserSession is null) return;
        _tabStrip.Render(_browserSession.State.Tabs, _activeTabId, _settings.Language);
    }

    private async Task OpenTabAsync()
    {
        if (_browserSession is null) return;
        var tab = _browserSession.OpenTab();
        if (tab is null)
        {
            MessageBox.Show(this, T("tooManyTabs"), "KOMOO");
            return;
        }
        await ActivateTabAsync(tab.Id);
    }

    private async Task SelectTabAsync(Guid tabId)
    {
        if (_browserSession is null) return;
        await ActivateTabAsync(tabId);
    }

    private async Task CloseTabAsync(Guid tabId)
    {
        if (_browserSession is null) return;
        var hasActiveDownload = false;
        if (_activeDownloads.TryGetValue(tabId, out var downloads))
        {
            try { hasActiveDownload = downloads.Any(item => item.State == CoreWebView2DownloadState.InProgress); }
            catch (Exception) { hasActiveDownload = true; }
        }
        if (hasActiveDownload)
        {
            MessageBox.Show(this, T("tabDownloadActive"), "KOMOO");
            return;
        }
        if (_usageAdapters.Remove(tabId, out var usageAdapter)) usageAdapter.Dispose();
        if (_webViews.Remove(tabId, out var web))
        {
            web.CoreWebView2?.Stop();
            _webHost.Children.Remove(web);
            try { web.Dispose(); } catch (Exception) { }
        }
        _activeDownloads.Remove(tabId);
        if (!_browserSession.CloseTab(tabId)) return;
        var state = _browserSession.State;
        var active = state.Tabs[Math.Clamp(state.ActiveTabIndex, 0, state.Tabs.Count - 1)];
        await ActivateTabAsync(active.Id);
    }

    private void ResumeSuspendedTabs()
    {
        if (_browserSession is null) return;
        foreach (var tab in _browserSession.State.Tabs.Where(item => item.IsSuspended).ToArray())
        {
            if (_webViews.TryGetValue(tab.Id, out var web))
            {
                try { web.CoreWebView2?.Resume(); } catch (Exception) { }
            }
            try { _browserSession.SetSuspended(tab.Id, false); }
            catch (Exception e) { WriteUpdateDiagnostic($"Memory saver could not update tab state {tab.Id}: {e.Message}"); }
        }
        RenderTabs();
    }

    private void TrackDownload(Guid tabId, CoreWebView2DownloadOperation operation)
    {
        if (!_activeDownloads.TryGetValue(tabId, out var operations))
            _activeDownloads[tabId] = operations = [];
        operations.Add(operation);
        operation.StateChanged += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (operation.State == CoreWebView2DownloadState.InProgress)
                operations.Add(operation);
            else
                operations.Remove(operation);
            if (operations.Count == 0) _activeDownloads.Remove(tabId);
        });
    }

    private async Task RunMemorySaverAsync()
    {
        if (_memorySaverRunning || !_settings.MemorySaverEnabled || _browserSession is null) return;
        _memorySaverRunning = true;
        try
        {
            var now = DateTime.UtcNow;
            var threshold = TimeSpan.FromMinutes(15);
            foreach (var tab in _browserSession.State.Tabs.ToArray())
            {
                try
                {
                    if (!_webViews.TryGetValue(tab.Id, out var web)) continue;
                    if (tab.IsSuspended)
                    {
                        if (web.CoreWebView2?.IsSuspended != true)
                        {
                            _browserSession.SetSuspended(tab.Id, false);
                            RenderTabs();
                        }
                        continue;
                    }
                    if (!MemorySaverPolicy.ShouldSuspend(tab, _activeTabId, now, threshold, new TabRuntimeActivity()))
                        continue;

                    var activity = await GetTabRuntimeActivityAsync(tab.Id, web);
                    // The UI may have switched/closed tabs while ExecuteScriptAsync was awaited.
                    if (!_webViews.TryGetValue(tab.Id, out var currentView) || !ReferenceEquals(currentView, web))
                        continue;
                    var currentTab = _browserSession.State.Tabs.FirstOrDefault(item => item.Id == tab.Id);
                    if (currentTab is not null
                        && MemorySaverPolicy.ShouldSuspend(currentTab, _activeTabId, DateTime.UtcNow, threshold, activity))
                        await SuspendTabAsync(tab.Id, web, activity);
                }
                catch (Exception e)
                {
                    WriteUpdateDiagnostic($"Memory saver skipped tab {tab.Id}: {e.Message}");
                }
            }
        }
        finally { _memorySaverRunning = false; }
    }

    private async Task<TabRuntimeActivity> GetTabRuntimeActivityAsync(Guid tabId, WebView2 web)
    {
        var core = web.CoreWebView2;
        if (core is null) return new TabRuntimeActivity { IsPlayingMedia = true };

        var isAudible = true;
        try { isAudible = core.IsDocumentPlayingAudio; }
        catch (Exception) { }
        if (isAudible) return new TabRuntimeActivity { IsAudible = true };

        var hasDownload = false;
        if (_activeDownloads.TryGetValue(tabId, out var downloads))
        {
            try { hasDownload = downloads.Any(item => item.State == CoreWebView2DownloadState.InProgress); }
            catch (Exception) { hasDownload = true; }
        }
        if (hasDownload) return new TabRuntimeActivity { HasActiveDownload = true };

        // Kick embeds may host a cross-origin player iframe; conservatively keep those tabs alive.
        if (Uri.TryCreate(core.Source, UriKind.Absolute, out var uri)
            && (uri.Host.Equals("kick.com", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".kick.com", StringComparison.OrdinalIgnoreCase)))
            return new TabRuntimeActivity { IsPlayingMedia = true };

        var playingMedia = true; // Fail safe: never suspend if the renderer cannot be inspected.
        try
        {
            var result = await core.ExecuteScriptAsync(
                "Array.from(document.querySelectorAll('video,audio')).some(m => !m.paused && !m.ended)")
                .WaitAsync(TimeSpan.FromSeconds(2));
            // ExecuteScriptAsync returns the JSON string "null" on script errors;
            // unknown results must be treated as active media, not as safe to suspend.
            if (!bool.TryParse(result.Trim(), out playingMedia)) playingMedia = true;
        }
        catch (Exception) { playingMedia = true; }

        return new TabRuntimeActivity { IsPlayingMedia = playingMedia };
    }

    private async Task SuspendTabAsync(Guid tabId, WebView2 web, TabRuntimeActivity activity)
    {
        var session = _browserSession;
        var core = web.CoreWebView2;
        if (session is null || core is null || web.Visibility != Visibility.Collapsed) return;
        try
        {
            session.UpdateTabSnapshot(tabId, core.Source, core.DocumentTitle);
            // Inactive WebView2 controls are already Collapsed; TrySuspendAsync preserves
            // page state while pausing timers/animations and reducing renderer memory.
            var accepted = await core.TrySuspendAsync();
            if (!accepted) return;

            if (!_webViews.TryGetValue(tabId, out var currentView) || !ReferenceEquals(currentView, web))
                return;
            var currentTab = session.State.Tabs.FirstOrDefault(item => item.Id == tabId);
            if (currentTab is null) return;

            var currentThreshold = TimeSpan.FromMinutes(15);
            var downloadActiveNow = false;
            if (_activeDownloads.TryGetValue(tabId, out var currentDownloads))
            {
                try { downloadActiveNow = currentDownloads.Any(item => item.State == CoreWebView2DownloadState.InProgress); }
                catch (Exception) { downloadActiveNow = true; }
            }
            var audibleNow = true;
            try { audibleNow = core.IsDocumentPlayingAudio; } catch (Exception) { }
            var stillEligible = _settings.MemorySaverEnabled && !downloadActiveNow && !audibleNow
                && MemorySaverPolicy.ShouldSuspend(currentTab, _activeTabId, DateTime.UtcNow, currentThreshold, activity);
            var suspended = core.IsSuspended && stillEligible;
            if (!suspended && core.IsSuspended) core.Resume();
            session.SetSuspended(tabId, suspended);
            RenderTabs();
        }
        catch (Exception e)
        {
            // Suspension is best-effort; a failed attempt must never close or reload the tab.
            WriteUpdateDiagnostic($"Memory saver could not suspend tab {tabId}: {e.Message}");
        }
    }

    private void ShowHistoryDialog()
    {
        var session = _browserSession;
        if (session is null) return;

        var dialog = new Window
        {
            Owner = this, Title = T("history"), Width = 720, Height = 540,
            MinWidth = 500, MinHeight = 340, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            WindowStyle = WindowStyle.ToolWindow, Background = this.Background,
            FlowDirection = _settings.Language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
        };
        var root = new DockPanel { Margin = new Thickness(10) };
        var top = new StackPanel();
        var search = new TextBox { Margin = new Thickness(0, 0, 0, 8), Padding = new Thickness(8, 5, 8, 5), ToolTip = T("searchHistory") };
        var actions = new WrapPanel();
        var delete = new Button { Content = _settings.Language == "ar" ? "حذف المحدد" : "Delete selected", Margin = new Thickness(3), Padding = new Thickness(8, 5, 8, 5) };
        var clear = new Button { Content = _settings.Language == "ar" ? "مسح السجل بالكامل" : "Clear all history", Margin = new Thickness(3), Padding = new Thickness(8, 5, 8, 5) };
        actions.Children.Add(delete); actions.Children.Add(clear);
        top.Children.Add(search); top.Children.Add(actions);
        var list = new ListBox();
        DockPanel.SetDock(top, Dock.Top); root.Children.Add(top); root.Children.Add(list); dialog.Content = root;

        void Refresh()
        {
            list.Items.Clear();
            foreach (var entry in session.SearchHistory(search.Text, 500))
                list.Items.Add(new ListBoxItem { Tag = entry,
                    Content = entry.Title + Environment.NewLine + entry.Url + Environment.NewLine + entry.VisitedUtc.ToLocalTime().ToString("g"),
                    Padding = new Thickness(6), Margin = new Thickness(1) });
        }
        delete.Click += (_, _) =>
        {
            if (list.SelectedItem is not ListBoxItem { Tag: HistoryEntry entry }) return;
            session.RemoveHistoryEntry(entry.Id); Refresh();
        };
        clear.Click += (_, _) =>
        {
            if (MessageBox.Show(dialog, _settings.Language == "ar" ? "هل تريد مسح سجل التصفح بالكامل؟" : "Clear the entire browsing history?",
                "KOMOO", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            session.ClearHistory(); Refresh();
        };
        search.TextChanged += (_, _) => Refresh();
        list.MouseDoubleClick += (_, _) =>
        {
            if (list.SelectedItem is ListBoxItem { Tag: HistoryEntry entry })
            { ActiveWeb?.CoreWebView2?.Navigate(entry.Url); dialog.Close(); }
        };
        Refresh(); dialog.Loaded += (_, _) => search.Focus(); dialog.ShowDialog();
    }

    private void ShowBookmarksManager()
    {
        var session = _browserSession;
        if (session is null) return;
        var core = ActiveWeb?.CoreWebView2;
        var url = core?.Source ?? "";
        var title = string.IsNullOrWhiteSpace(core?.DocumentTitle) ? url : core!.DocumentTitle;
        var manager = new BookmarkManagerWindow(this, session, _settings.Language,
            target => ActiveWeb?.CoreWebView2?.Navigate(target), url, title);
        manager.ShowDialog();
    }

    private void ShowShortcutManager()
    {
        var defaults = HomePage.DefaultShortcuts(Path.Combine(_dataFolder, "components"));
        var edited = _settings.BeginShortcutEdit(defaults);
        new ShortcutManagerWindow(this, edited, _settings.Language).ShowDialog();
        if (!_settings.EndShortcutEdit(defaults, edited)) return;
        _store.Save(_settings);
        if (_showingHome) NavigateHome();
    }

    private void ChooseDataFolder()
    {
        var dialog = new OpenFolderDialog { Title = T("pickFolder") };
        if (dialog.ShowDialog(this) != true) return;
        if (!DataFolder.CanMoveTo(_dataFolder, dialog.FolderName))
        {
            MessageBox.Show(this, T("badFolder"), "KOMOO");
            return;
        }
        _settings.PendingDataFolder = dialog.FolderName;
        _settings.LastFailedDataFolder = null;
        _settings.LastDataFolderMoveError = null;
        _store.Save(_settings);
        _cancelMove.Visibility = Visibility.Visible;
        MessageBox.Show(this, T("restartToMove"), "KOMOO");
    }

    private static UpdateManager CreateCoreUpdateManager()
    {
#if KOMOO_LOCAL_UPDATE_TEST
        var localSourcePath = Environment.GetEnvironmentVariable("KOMOO_TEST_UPDATE_SOURCE");
        if (!string.IsNullOrWhiteSpace(localSourcePath))
        {
            var allowDowngrade = string.Equals(
                Environment.GetEnvironmentVariable("KOMOO_TEST_ALLOW_DOWNGRADE"),
                "true",
                StringComparison.OrdinalIgnoreCase);
            WriteUpdateDiagnostic($"TEST ONLY: local update source enabled at '{Path.GetFullPath(localSourcePath)}'; allowDowngrade={allowDowngrade}.");
            var source = new TracingUpdateSource(new SimpleFileSource(new DirectoryInfo(localSourcePath)));
            return new UpdateManager(
                source,
                new UpdateOptions { AllowVersionDowngrade = allowDowngrade });
        }
#endif
        return new UpdateManager(new GithubSource(Repository, null, false));
    }

#if KOMOO_LOCAL_UPDATE_TEST
    private sealed class TracingUpdateSource : IUpdateSource
    {
        private readonly SimpleFileSource _inner;

        public TracingUpdateSource(SimpleFileSource inner) => _inner = inner;

        public Task<VelopackAssetFeed> GetReleaseFeed(
            Velopack.Logging.IVelopackLogger logger,
            string? appId,
            string channel,
            Guid? stagingId = null,
            VelopackAsset? latestLocalRelease = null)
            => _inner.GetReleaseFeed(logger, appId, channel, stagingId, latestLocalRelease);

        public Task DownloadReleaseEntry(
            Velopack.Logging.IVelopackLogger logger,
            VelopackAsset releaseEntry,
            string localFile,
            Action<int> progress,
            CancellationToken cancelToken = default)
        {
            WriteUpdateDiagnostic($"TEST SOURCE DOWNLOAD: {releaseEntry.FileName} ({releaseEntry.Size} bytes)");
            return _inner.DownloadReleaseEntry(logger, releaseEntry, localFile, progress, cancelToken);
        }
    }
#endif

    private static void WriteUpdateDiagnostic(string message)
    {
        try
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KOMOO", "logs");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "update-diagnostics.log");
            if (File.Exists(path) && new FileInfo(path).Length > 512 * 1024)
            {
                var previous = path + ".1";
                if (File.Exists(previous)) File.Delete(previous);
                File.Move(path, previous);
            }
            File.AppendAllText(path, $"[{DateTimeOffset.Now:O}] {message}{Environment.NewLine}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private Task UpdateAsync()
    {
        WriteUpdateDiagnostic("Updater window construction started.");
        var appVersion = typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        var window = new ComponentUpdatesWindow(
            appVersion,
            Path.Combine(_dataFolder, "components"),
            _settings.Language,
            ComponentUpdateConfiguration.ManifestUri,
            ComponentUpdateConfiguration.SignatureUri,
            ComponentUpdateConfiguration.PinnedPublicKeyPem,
            CheckCoreUpdateAsync,
            InstallCoreUpdateAsync,
            CreateCoreUpdateManager().IsInstalled)
        {
            Owner = this
        };
        WriteUpdateDiagnostic("Updater window constructed; ShowDialog starting.");
        window.ShowDialog();
        WriteUpdateDiagnostic("Updater ShowDialog returned.");
        return Task.CompletedTask;
    }

    private async Task<CoreUpdateStatus> CheckCoreUpdateAsync()
    {
        var manager = CreateCoreUpdateManager();
        WriteUpdateDiagnostic($"Check started; installed={manager.IsInstalled}; portable={manager.IsPortable}; current={manager.CurrentVersion}");
        if (!manager.IsInstalled)
        {
            WriteUpdateDiagnostic("Check stopped: this build is not a Velopack installation.");
            throw new InvalidOperationException(T("notInstalled"));
        }

        var update = await manager.CheckForUpdatesAsync();
        _pendingCoreUpdateManager = manager;
        _pendingCoreUpdate = update;
        if (update is null)
        {
            WriteUpdateDiagnostic("No update available.");
            return new CoreUpdateStatus(null, 0, 0, false);
        }

        var deltas = update.DeltasToTarget;
        var deltaBytes = deltas.Sum(asset => asset.Size);
        var deltaDescription = deltas.Length == 0 ? "none"
            : string.Join("; ", deltas.Select(asset => $"{asset.FileName} ({asset.Size} bytes)"));
        var baseDescription = update.BaseRelease is null ? "installed-version candidate"
            : $"{update.BaseRelease.FileName} ({update.BaseRelease.Version})";
        WriteUpdateDiagnostic($"Update plan: target={update.TargetFullRelease.Version}; full={update.TargetFullRelease.FileName} ({update.TargetFullRelease.Size} bytes); base={baseDescription}; deltaCount={deltas.Length}; deltaBytes={deltaBytes}; deltas={deltaDescription}; downgrade={update.IsDowngrade}");
        return new CoreUpdateStatus(
            update.TargetFullRelease.Version.ToString(),
            update.TargetFullRelease.Size,
            deltaBytes,
            update.IsDowngrade);
    }

    private async Task InstallCoreUpdateAsync()
    {
        if (_pendingCoreUpdateManager is null || _pendingCoreUpdate is null)
            throw new InvalidOperationException(T("upToDate"));

        _update.IsEnabled = false;
        var timer = Stopwatch.StartNew();
        try
        {
            var manager = _pendingCoreUpdateManager;
            var update = _pendingCoreUpdate;
            await manager.DownloadUpdatesAsync(update,
                percent => Dispatcher.BeginInvoke(() => _update.Content = $"{T("updating")} {percent}%"));

            timer.Stop();
            var pending = manager.UpdatePendingRestart;
            WriteUpdateDiagnostic($"Download completed in {timer.Elapsed}; pendingRestart={(pending is null ? "none" : $"{pending.FileName} ({pending.Size} bytes)")}. Check the Velopack log for whether a delta fallback occurred.");

            if (MessageBox.Show(this, T("updateReady"), "KOMOO", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                manager.ApplyUpdatesAndRestart(update.TargetFullRelease);
        }
        catch (Exception e)
        {
            timer.Stop();
            WriteUpdateDiagnostic($"Update failed after {timer.Elapsed}: {e}");
            throw;
        }
        finally
        {
            _update.IsEnabled = true;
            _update.Content = T("update");
        }
    }


    private enum FullscreenMode { Normal, AppOnly, Immersive }

    private void HandleFullscreenKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _fullscreenMode != FullscreenMode.Normal)
        {
            SetFullscreenMode(FullscreenMode.Normal);
            e.Handled = true;
        }
        else if (e.Key == Key.F11)
        {
            var appOnly = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
            var target = appOnly ? FullscreenMode.AppOnly : FullscreenMode.Immersive;
            SetFullscreenMode(_fullscreenMode == target ? FullscreenMode.Normal : target);
            e.Handled = true;
        }
    }

    private void SetFullscreenMode(FullscreenMode mode)
    {
        if (mode == _fullscreenMode) return;

        if (mode == FullscreenMode.Normal)
        {
            _fullscreenExit.Visibility = Visibility.Collapsed;
            Grid.SetRow(_fullscreenExit, 0);
            Grid.SetRowSpan(_fullscreenExit, 2);
            _fullscreenHoverTimer.Stop();
            _toolbarRevealRequested = false;
            _toolbar!.Visibility = Visibility.Visible;
            var restoreTransform = (TranslateTransform)_toolbar.RenderTransform;
            restoreTransform.BeginAnimation(TranslateTransform.YProperty, null);
            restoreTransform.Y = 0;
        }
        else
        {
            _fullscreenHoverTimer.Start();
        }

        if (_fullscreenMode == FullscreenMode.Normal)
        {
            _savedWindowStyle = WindowStyle;
            _savedResizeMode = ResizeMode;
            CaptureNormalBounds();
            _savedWindowState = WindowState;
            _savedBounds = _lastNormalBounds.Width >= MinWidth && _lastNormalBounds.Height >= MinHeight
                ? _lastNormalBounds : RestoreBounds;
            if (_savedBounds.Width < MinWidth || _savedBounds.Height < MinHeight)
                _savedBounds = new Rect(Left, Top, Math.Max(MinWidth, Width), Math.Max(MinHeight, Height));
        }

        if (mode == FullscreenMode.Normal)
        {
            WindowStyle = _savedWindowStyle;
            ResizeMode = _savedResizeMode;
            WindowState = WindowState.Normal;
            Left = _savedBounds.Left;
            Top = _savedBounds.Top;
            var workArea = SystemParameters.WorkArea;
            Width = Math.Clamp(_savedBounds.Width, MinWidth, Math.Max(MinWidth, workArea.Width));
            Height = Math.Clamp(_savedBounds.Height, MinHeight, Math.Max(MinHeight, workArea.Height));
            Left = Math.Clamp(_savedBounds.Left, workArea.Left, Math.Max(workArea.Left, workArea.Right - Width));
            Top = Math.Clamp(_savedBounds.Top, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - Height));
            WindowState = _savedWindowState;
        }
        else
        {
            _toolbar!.Visibility = Visibility.Collapsed;
            ResizeMode = ResizeMode.NoResize;
            if (mode == FullscreenMode.Immersive)
            {
                // A borderless maximized WPF window still uses the work area (excluding
                // the taskbar). Use the full primary-screen bounds for true immersive mode.
                WindowState = WindowState.Normal;
                WindowStyle = WindowStyle.None;
                Left = 0;
                Top = 0;
                Width = SystemParameters.PrimaryScreenWidth;
                Height = SystemParameters.PrimaryScreenHeight;
            }
            else
            {
                // Borderless work-area fullscreen: the Windows taskbar remains visible.
                WindowStyle = WindowStyle.None;
                var workArea = SystemParameters.WorkArea;
                Left = workArea.Left;
                Top = workArea.Top;
                Width = workArea.Width;
                Height = workArea.Height;
            }
        }

        _fullscreenMode = mode;
        if (mode != FullscreenMode.Normal)
        {
            _fullscreenExit.Visibility = Visibility.Visible;
            Grid.SetRow(_fullscreenExit, 0);
            Grid.SetRowSpan(_fullscreenExit, 2);
            _toolbarRevealRequested = false;
            _toolbar!.Visibility = Visibility.Collapsed;
            ((TranslateTransform)_toolbar.RenderTransform).Y = -Math.Max(1, _toolbar.ActualHeight);
        }
    }

    private Rect _lastNormalBounds;

    private void CaptureNormalBounds()
    {
        if (_fullscreenMode != FullscreenMode.Normal || WindowState != WindowState.Normal
            || !double.IsFinite(Left) || !double.IsFinite(Top)
            || Width < MinWidth || Height < MinHeight) return;
        _lastNormalBounds = new Rect(Left, Top, Width, Height);
    }

    private void UpdateFullscreenToolbarReveal()
    {
        if (_fullscreenMode == FullscreenMode.Normal || _toolbar is null) return;
        if (!GetCursorPos(out var cursor)) return;

        Point local;
        try { local = PointFromScreen(new Point(cursor.X, cursor.Y)); }
        catch (InvalidOperationException) { return; }

        var addressFocused = _address.IsKeyboardFocusWithin;
        var nearTopEdge = local.Y >= -1 && local.Y <= 3
            && local.X >= 0 && local.X <= ActualWidth;
        var overToolbar = _toolbar.Visibility == Visibility.Visible
            && local.Y >= 0 && local.Y <= _toolbar.ActualHeight + 6
            && local.X >= 0 && local.X <= ActualWidth;

        if (addressFocused || nearTopEdge || overToolbar)
            ShowFullscreenToolbar();
        else
            HideFullscreenToolbar();
    }

    private void ShowFullscreenToolbar()
    {
        if (_toolbar is null || _toolbarRevealRequested) return;
        _toolbarRevealRequested = true;
        _toolbar.Visibility = Visibility.Visible;
        // Keep the exit affordance in the content row while the toolbar is revealed,
        // so it cannot cover the right-aligned language/data/update controls.
        Grid.SetRow(_fullscreenExit, 1);
        Grid.SetRowSpan(_fullscreenExit, 1);
        var transform = (TranslateTransform)_toolbar.RenderTransform;
        var from = transform.Y;
        var to = 0d;
        var animation = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(190))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        transform.BeginAnimation(TranslateTransform.YProperty, animation);
    }

    private void HideFullscreenToolbar()
    {
        if (_toolbar is null || !_toolbarRevealRequested) return;
        _toolbarRevealRequested = false;
        var transform = (TranslateTransform)_toolbar.RenderTransform;
        var from = transform.Y;
        var to = -Math.Max(1, _toolbar.ActualHeight);
        var animation = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        animation.Completed += (_, _) =>
        {
            if (!_toolbarRevealRequested && _fullscreenMode != FullscreenMode.Normal)
            {
                _toolbar.Visibility = Visibility.Collapsed;
                Grid.SetRow(_fullscreenExit, 0);
                Grid.SetRowSpan(_fullscreenExit, 2);
            }
        };
        transform.BeginAnimation(TranslateTransform.YProperty, animation);
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint point);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private void UseDarkTitleBar()
    {
        var on = 1; // DWMWA_USE_IMMERSIVE_DARK_MODE
        _ = DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref on, sizeof(int));
    }
}
