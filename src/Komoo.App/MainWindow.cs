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
    private readonly WebView2 _web = new() { FlowDirection = FlowDirection.LeftToRight };
    private readonly TextBox _address = new() { FlowDirection = FlowDirection.LeftToRight };
    private readonly Button _back = new() { Content = "◀" }, _forward = new() { Content = "▶" },
        _reload = new() { Content = "⟳" }, _home = new(), _go = new() { Content = "➜" },
        _fullscreenTaskbar = new() { Content = "▣" }, _fullscreenImmersive = new() { Content = "⛶" },
        _update = new(), _data = new(), _language = new(), _cancelMove = new(), _ads = new() { IsEnabled = false };
    private readonly AdBlock _adBlock = new();
    private readonly string _dataFolder;
    private readonly bool _usingFallback, _moveFailed;
    private bool _showingHome;
    private DockPanel? _toolbar;
    private FullscreenMode _fullscreenMode;
    private WindowStyle _savedWindowStyle;
    private ResizeMode _savedResizeMode;
    private WindowState _savedWindowState;
    private Rect _savedBounds;
    private readonly DispatcherTimer _fullscreenHoverTimer = new() { Interval = TimeSpan.FromMilliseconds(70) };
    private bool _toolbarRevealRequested;
    private bool _pageFullscreenOwnsMode;

    public MainWindow()
    {
        _settings = _store.Load();

        var local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KOMOO-Data");
        var preferred = DriveInfo.GetDrives().Any(d => d.Name == @"D:\" && d.DriveType == DriveType.Fixed && d.IsReady)
            ? @"D:\KOMOO-Data" : local;
        (_dataFolder, _usingFallback, _moveFailed) = DataFolder.Resolve(_store, _settings, preferred, local);

        Title = "KOMOO " + (typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "");
        Width = 1200; Height = 760; MinWidth = 700; MinHeight = 450;
        Background = (Brush)Application.Current.FindResource("Back");

        var bar = new DockPanel { Margin = new Thickness(6) };
        _toolbar = bar;
        bar.RenderTransform = new TranslateTransform();
        _fullscreenHoverTimer.Tick += (_, _) => UpdateFullscreenToolbarReveal();
        foreach (var button in new[] { _back, _forward, _reload, _home, _go, _fullscreenTaskbar, _fullscreenImmersive })
        {
            DockPanel.SetDock(button, Dock.Left);
            bar.Children.Add(button);
        }
        foreach (var button in new[] { _language, _data, _update, _ads, _cancelMove })
        {
            DockPanel.SetDock(button, Dock.Right);
            bar.Children.Add(button);
        }
        bar.Children.Add(_address);

        var root = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top);
        root.Children.Add(bar);
        root.Children.Add(_web);
        Content = root;

        _back.Click += (_, _) => { if (_web.CoreWebView2 is not null) _web.GoBack(); };
        _forward.Click += (_, _) => { if (_web.CoreWebView2 is not null) _web.GoForward(); };
        _reload.Click += (_, _) => _web.CoreWebView2?.Reload();
        _home.Click += (_, _) => NavigateHome();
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
            if (string.IsNullOrWhiteSpace(_settings.PendingDataFolder)) return;
            _settings.PendingDataFolder = null;
            _store.Save(_settings);
            _cancelMove.Visibility = Visibility.Collapsed;
            MessageBox.Show(this, T("moveCanceled"), "KOMOO");
        };
        _ads.Click += async (_, _) =>
        {
            if (!await _adBlock.SetEnabledAsync(!_settings.BlockAds)) return;
            _settings.BlockAds = !_settings.BlockAds;
            _store.Save(_settings);
            ApplyLanguage();
            if (!_showingHome) _web.CoreWebView2?.Reload();
        };
        _update.Click += async (_, _) => await UpdateAsync();

        ApplyLanguage();
        SourceInitialized += (_, _) => UseDarkTitleBar();
        Loaded += async (_, _) => await StartAsync();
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
        _data.Content = T("data");
        _data.ToolTip = _dataFolder;
        _cancelMove.Content = T("cancelMove");
        _cancelMove.Visibility = string.IsNullOrWhiteSpace(_settings.PendingDataFolder)
            ? Visibility.Collapsed : Visibility.Visible;
        _language.Content = T("language");
        _ads.Content = T(_settings.BlockAds ? "adsOn" : "adsOff");
        _ads.ToolTip = T("adsTip");
    }

    private void NavigateAddress()
    {
        if (_web.CoreWebView2 is null) return;
        var target = AddressInput.Resolve(_address.Text);
        _showingHome = false;
        _web.CoreWebView2.Navigate(target.AbsoluteUri);
    }

    private void NavigateHome()
    {
        _showingHome = true;
        _address.Text = "";
        _web.NavigateToString(HomePage.Build(_settings.Language));
    }

    private async Task StartAsync()
    {
        if (_moveFailed) MessageBox.Show(this, T("moveFailed"), "KOMOO");
        if (_usingFallback) MessageBox.Show(this, T("fallback") + "\n" + _dataFolder, "KOMOO");
        try
        {
            var options = new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true };
            var environment = await CoreWebView2Environment.CreateAsync(null, Path.Combine(_dataFolder, "browser"), options);
            await _web.EnsureCoreWebView2Async(environment);
        }
        catch (Exception e)
        {
            MessageBox.Show(this, T("noWebView") + "\n\n" + e.Message, "KOMOO");
            return;
        }
        var core = _web.CoreWebView2;
        core.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Dark;
        await _adBlock.LoadAsync(core.Profile, _dataFolder, _settings.BlockAds);
        _ads.IsEnabled = _adBlock.Available;
        core.ContainsFullScreenElementChanged += (_, _) =>
        {
            if (core.ContainsFullScreenElement)
            {
                // Page video fullscreen must not downgrade a mode the user already chose.
                _pageFullscreenOwnsMode = _fullscreenMode == FullscreenMode.Normal;
                if (_pageFullscreenOwnsMode)
                    SetFullscreenMode(FullscreenMode.AppOnly);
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
            if (!_showingHome && !string.IsNullOrWhiteSpace(core.Source))
                _address.Text = core.Source;
        };
        core.HistoryChanged += (_, _) => { _back.IsEnabled = core.CanGoBack; _forward.IsEnabled = core.CanGoForward; };
        core.NavigationStarting += (_, e) =>
        {
            if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) && uri.Scheme != "about")
                _showingHome = false;
        };
        core.NavigationCompleted += (_, _) =>
        {
            if (string.Equals(core.Source, "about:blank", StringComparison.OrdinalIgnoreCase))
            {
                _showingHome = true;
                _address.Text = "";
            }
        };
        NavigateHome();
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
        _store.Save(_settings);
        _cancelMove.Visibility = Visibility.Visible;
        MessageBox.Show(this, T("restartToMove"), "KOMOO");
    }

    private static void WriteUpdateDiagnostic(string message)
    {
        try
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "KOMOO", "logs");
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

    private async Task UpdateAsync()
    {
        _update.IsEnabled = false;
        var timer = Stopwatch.StartNew();
        try
        {
            var manager = new UpdateManager(new GithubSource(Repository, null, false));
            WriteUpdateDiagnostic($"Check started; installed={manager.IsInstalled}; portable={manager.IsPortable}; current={manager.CurrentVersion}");
            if (!manager.IsInstalled)
            {
                WriteUpdateDiagnostic("Check stopped: this build is not a Velopack installation.");
                MessageBox.Show(this, T("notInstalled"), "KOMOO");
                return;
            }

            var update = await manager.CheckForUpdatesAsync();
            if (update is null)
            {
                WriteUpdateDiagnostic("No update available.");
                MessageBox.Show(this, T("upToDate"), "KOMOO");
                return;
            }

            var deltas = update.DeltasToTarget;
            var deltaBytes = deltas.Sum(asset => asset.Size);
            var deltaDescription = deltas.Length == 0
                ? "none"
                : string.Join("; ", deltas.Select(asset => $"{asset.FileName} ({asset.Size} bytes)"));
            var baseDescription = update.BaseRelease is null
                ? "installed-version candidate"
                : $"{update.BaseRelease.FileName} ({update.BaseRelease.Version})";
            WriteUpdateDiagnostic(
                $"Update plan: target={update.TargetFullRelease.Version}; full={update.TargetFullRelease.FileName} ({update.TargetFullRelease.Size} bytes); base={baseDescription}; deltaCount={deltas.Length}; deltaBytes={deltaBytes}; deltas={deltaDescription}; downgrade={update.IsDowngrade}");

            await manager.DownloadUpdatesAsync(update,
                percent => Dispatcher.BeginInvoke(() => _update.Content = $"{T("updating")} {percent}%"));

            timer.Stop();
            var pending = manager.UpdatePendingRestart;
            WriteUpdateDiagnostic(
                $"Download completed in {timer.Elapsed}; pendingRestart={(pending is null ? "none" : $"{pending.FileName} ({pending.Size} bytes)")}. Check the Velopack log for whether a delta fallback occurred.");

            if (MessageBox.Show(this, T("updateReady"), "KOMOO", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                manager.ApplyUpdatesAndRestart(update.TargetFullRelease);
        }
        catch (Exception e)
        {
            timer.Stop();
            WriteUpdateDiagnostic($"Update failed after {timer.Elapsed}: {e}");
            MessageBox.Show(this, T("updateFailed") + "\n\n" + e.Message, "KOMOO");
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
            _savedWindowState = WindowState;
            _savedBounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        }

        if (mode == FullscreenMode.Normal)
        {
            WindowStyle = _savedWindowStyle;
            ResizeMode = _savedResizeMode;
            WindowState = WindowState.Normal;
            Left = _savedBounds.Left;
            Top = _savedBounds.Top;
            Width = _savedBounds.Width;
            Height = _savedBounds.Height;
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
            _toolbarRevealRequested = false;
            _toolbar!.Visibility = Visibility.Collapsed;
            ((TranslateTransform)_toolbar.RenderTransform).Y = -Math.Max(1, _toolbar.ActualHeight);
        }
    }

    private void UpdateFullscreenToolbarReveal()
    {
        if (_fullscreenMode == FullscreenMode.Normal || _toolbar is null) return;
        if (!GetCursorPos(out var cursor)) return;

        Point local;
        try { local = PointFromScreen(new Point(cursor.X, cursor.Y)); }
        catch (InvalidOperationException) { return; }

        var addressFocused = _address.IsKeyboardFocusWithin;
        var nearTopEdge = local.Y <= 3;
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
                _toolbar.Visibility = Visibility.Collapsed;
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
