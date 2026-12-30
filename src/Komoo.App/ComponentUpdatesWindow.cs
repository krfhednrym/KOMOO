using System.IO;
using System.Diagnostics;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Komoo.Core.Updates;

namespace Komoo.App;

public sealed record CoreUpdateStatus(string? AvailableVersion, long FullPackageBytes, long DeltaBytes, bool IsDowngrade);

public sealed class ComponentUpdatesWindow : Window
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly string _appVersion;
    private readonly string _componentsRoot;
    private readonly string _language;
    private readonly Uri? _manifestUri;
    private readonly Uri? _signatureUri;
    private readonly string? _publicKeyPem;
    private readonly Func<Task<CoreUpdateStatus>> _checkCoreUpdate;
    private readonly Func<Task> _installCoreUpdate;
    private readonly bool _coreUpdatesAvailable;
    private readonly Button _migrationInstall = new();
    private readonly TextBlock _coreStatus = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 8) };
    private readonly StackPanel _componentList = new() { Margin = new Thickness(0, 8, 0, 8) };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
    private readonly Button _refresh = new();
    private readonly Button _coreUpdate = new();
    private readonly Button _coreInstall = new();

    public ComponentUpdatesWindow(
        string appVersion,
        string componentsRoot,
        string language,
        Uri? manifestUri,
        Uri? signatureUri,
        string? publicKeyPem,
        Func<Task<CoreUpdateStatus>> checkCoreUpdate,
        Func<Task> installCoreUpdate,
        bool coreUpdatesAvailable)
    {
        _appVersion = appVersion;
        _componentsRoot = componentsRoot;
        _language = language == "ar" ? "ar" : "en";
        _manifestUri = manifestUri;
        _signatureUri = signatureUri;
        _publicKeyPem = publicKeyPem;
        _checkCoreUpdate = checkCoreUpdate;
        _installCoreUpdate = installCoreUpdate;
        _coreUpdatesAvailable = coreUpdatesAvailable;

        Title = _language == "ar" ? "تحديثات KOMOO" : "KOMOO Updates";
        System.Windows.Automation.AutomationProperties.SetAutomationId(this, "KOMOO.UpdateWindow");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_coreStatus, "KOMOO.CoreUpdateStatus");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_coreUpdate, "KOMOO.CheckCoreUpdate");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_coreInstall, "KOMOO.InstallCoreUpdate");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_migrationInstall, "KOMOO.InstallManagedBuild");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_refresh, "KOMOO.CheckComponents");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_status, "KOMOO.UpdateStatus");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_componentList, "KOMOO.ComponentList");
        Width = 760;
        Height = 680;
        MinWidth = 620;
        MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FlowDirection = _language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        Background = new SolidColorBrush(Color.FromRgb(15, 27, 45));
        Foreground = Brushes.White;

        var root = new DockPanel { Margin = new Thickness(18) };
        var header = new StackPanel();
        var mainHeader = new TextBlock
        {
            Text = _language == "ar" ? "تحديثات البرنامج والمكونات" : "Application and component updates",
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 12)
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(mainHeader, "KOMOO.UpdateWindowHeader");
        header.Children.Add(mainHeader);

        var corePanel = new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(48, 75, 105)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 12)
        };
        var coreStack = new StackPanel();
        var coreHeader = new TextBlock
        {
            Text = _language == "ar" ? "تحديث التطبيق الأساسي" : "Full Application / Core Update",
            FontWeight = FontWeights.SemiBold,
            FontSize = 16
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(coreHeader, "KOMOO.CoreUpdateHeader");
        coreStack.Children.Add(coreHeader);
        var coreInstalledVersion = new TextBlock
        {
            Text = (_language == "ar" ? "الإصدار المثبت: " : "Installed version: ") + _appVersion,
            Margin = new Thickness(0, 5, 0, 8),
            Foreground = Brushes.LightGray
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(coreInstalledVersion, "KOMOO.CoreInstalledVersion");
        coreStack.Children.Add(coreInstalledVersion);
        _coreUpdate.Content = _language == "ar" ? "فحص تحديث البرنامج" : "Check core update";
        _coreUpdate.HorizontalAlignment = HorizontalAlignment.Left;
        _coreUpdate.Click += async (_, _) =>
        {
            _coreUpdate.IsEnabled = false;
            _coreStatus.Text = Text("Checking for a core update…", "جارٍ فحص تحديث التطبيق الأساسي…");
            try
            {
                var status = await _checkCoreUpdate();
                _coreStatus.Text = status.AvailableVersion is null
                    ? Text("KOMOO is up to date.", "البرنامج محدّث بالفعل.")
                    : Text("Update available: ", "يتوفر تحديث: ") + status.AvailableVersion
                        + Text(" | Full package: ", " | الحزمة الكاملة: ") + status.FullPackageBytes.ToString("N0")
                        + Text(" bytes | Delta: ", " بايت | التحديث التفاضلي: ") + status.DeltaBytes.ToString("N0")
                        + Text(" bytes", " بايت")
                        + (status.IsDowngrade ? Text(" | Downgrade candidate", " | إصدار أقدم") : "");
                _coreInstall.IsEnabled = status.AvailableVersion is not null;
            }
            catch (Exception e)
            {
                _coreStatus.Text = Text("Core update check failed: ", "فشل فحص تحديث التطبيق: ") + e.Message;
                _coreInstall.IsEnabled = false;
            }
            finally { _coreUpdate.IsEnabled = true; }
        };
        _coreInstall.Content = _language == "ar" ? "تنزيل وتثبيت تحديث البرنامج" : "Download and install core update";
        _coreInstall.IsEnabled = false;
        _coreInstall.HorizontalAlignment = HorizontalAlignment.Left;
        _coreInstall.Margin = new Thickness(0, 0, 0, 6);
        _coreInstall.Click += async (_, _) =>
        {
            _coreInstall.IsEnabled = false;
            try { await _installCoreUpdate(); }
            catch (Exception e) { _coreStatus.Text = Text("Core update failed: ", "فشل تحديث التطبيق: ") + e.Message; }
            finally { _coreInstall.IsEnabled = true; }
        };
        _coreUpdate.IsEnabled = _coreUpdatesAvailable;
        _coreInstall.IsEnabled = false;
        _migrationInstall.Content = Text("Switch to automatic updates (one-time setup)", "تفعيل التحديث التلقائي (إعداد لمرة واحدة)");
        _migrationInstall.HorizontalAlignment = HorizontalAlignment.Left;
        _migrationInstall.Visibility = _coreUpdatesAvailable ? Visibility.Collapsed : Visibility.Visible;
        _migrationInstall.Click += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://github.com/krfhednrym/KOMOO/releases/latest")
                {
                    UseShellExecute = true
                });
                _coreStatus.Text = Text(
                    "Download and run the KOMOO MSI installer once. It installs the managed updater while keeping your existing browser data and settings. After installation, launch the installed KOMOO shortcut; future core updates will be delivered in-app.",
                    "نزّل وشغّل ملف تثبيت KOMOO بصيغة MSI مرة واحدة. سيثبّت نظام التحديث مع الحفاظ على بيانات المتصفح والإعدادات الحالية. بعد التثبيت افتح KOMOO من الاختصار الجديد؛ وبعدها ستصل تحديثات البرنامج من داخله.");
            }
            catch (Exception e)
            {
                _coreStatus.Text = Text("Could not open the release page: ", "تعذر فتح صفحة الإصدارات: ") + e.Message;
            }
        };
        coreStack.Children.Add(_coreUpdate);
        coreStack.Children.Add(_coreStatus);
        coreStack.Children.Add(_coreInstall);
        coreStack.Children.Add(_migrationInstall);
        corePanel.Child = coreStack;
        header.Children.Add(corePanel);

        var componentHeader = new DockPanel();
        var title = new TextBlock
        {
            Text = _language == "ar" ? "تحديثات المكونات والإضافات" : "Components / Add-ons Update",
            FontWeight = FontWeights.SemiBold,
            FontSize = 16,
            VerticalAlignment = VerticalAlignment.Center
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(title, "KOMOO.ComponentUpdateHeader");
        DockPanel.SetDock(title, Dock.Left);
        componentHeader.Children.Add(title);
        _refresh.Content = _language == "ar" ? "فحص المكونات" : "Check components";
        _refresh.HorizontalAlignment = HorizontalAlignment.Right;
        _refresh.Click += async (_, _) => await RefreshAsync();
        DockPanel.SetDock(_refresh, Dock.Right);
        componentHeader.Children.Add(_refresh);
        header.Children.Add(componentHeader);
        header.Children.Add(_status);

        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        scroll.Content = _componentList;
        root.Children.Add(scroll);
        Content = root;

        Loaded += async (_, _) => await RefreshAsync();
    }

    private bool IsConfigured =>
        _manifestUri?.Scheme == Uri.UriSchemeHttps
        && _signatureUri?.Scheme == Uri.UriSchemeHttps
        && !string.IsNullOrWhiteSpace(_publicKeyPem);

    private string Text(string english, string arabic) => _language == "ar" ? arabic : english;

    private async Task RefreshAsync()
    {
        if (!IsConfigured)
        {
            _componentList.Children.Clear();
            var installed = ComponentUpdateManager.GetInstalledComponents(_componentsRoot);
            foreach (var component in installed)
                AddLocalComponentRow(component);

            _status.Text = installed.Count == 0
                ? (_coreUpdatesAvailable
                    ? Text(
                        "The signed component feed is not configured, and no local components were found. Managed core updates remain available above.",
                        "لم يتم إعداد مصدر تحديث المكونات الموقّع ولم يتم العثور على مكونات محلية. تحديث التطبيق المُدار متاح بالأعلى.")
                    : Text(
                        "The signed component feed is not configured and no local components were found. Use the one-time MSI setup above to enable in-app core updates.",
                        "لم يتم إعداد مصدر تحديث المكونات ولم يتم العثور على مكونات محلية. استخدم تثبيت MSI لمرة واحدة بالأعلى لتفعيل تحديث البرنامج من داخله."))
                : Text(
                    "Signed component downloads are not configured yet. Locally installed components remain visible below; disable, re-enable and roll back are still available. New component downloads require the pinned public key and signed feed.",
                    "تنزيل المكونات الموقّع غير مهيأ بعد. تظل المكونات المثبتة محليًا ظاهرة بالأسفل مع إمكانية التعطيل وإعادة التفعيل والرجوع لإصدار سابق. تنزيل مكونات جديدة يتطلب المفتاح العام المثبّت ومصدرًا موقّعًا.");
            _refresh.IsEnabled = false;
            return;
        }

        _refresh.IsEnabled = false;
        _status.Text = Text("Verifying signed component manifest…", "جارٍ التحقق من توقيع قائمة المكونات…");
        try
        {
            var signature = await DownloadSignatureAsync(_signatureUri!);
            var manager = new ComponentUpdateManager(Http);
            var availability = await manager.CheckAsync(
                _manifestUri!, signature, _publicKeyPem!, _appVersion, _componentsRoot);
            _componentList.Children.Clear();
            if (availability.Count == 0)
                _status.Text = Text("No independently updateable components are published.", "لا توجد مكونات مستقلة منشورة للتحديث.");
            else
                _status.Text = Text("Signed component feed verified.", "تم التحقق من مصدر تحديث المكونات.");

            foreach (var item in availability)
                AddComponentRow(manager, item);
        }
        catch (Exception e)
        {
            _componentList.Children.Clear();
            var inventoryStatus = "";
            try
            {
                // A feed/network/signature failure must not hide components that
                // are already installed locally: users still need disable and rollback.
                var installed = ComponentUpdateManager.GetInstalledComponents(_componentsRoot);
                foreach (var component in installed)
                    AddLocalComponentRow(component);
                if (installed.Count > 0)
                    inventoryStatus = Text(
                        " Installed components remain available below for disable, re-enable and rollback.",
                        " تظل المكونات المثبتة ظاهرة بالأسفل للتعطيل وإعادة التفعيل والرجوع لإصدار سابق.");
            }
            catch (Exception inventoryError)
            {
                inventoryStatus = Text(
                    " Local component inventory could not be read: ",
                    " تعذرت قراءة قائمة المكونات المحلية: ") + inventoryError.Message;
            }
            _status.Text = Text("Component update check failed: ", "فشل فحص تحديث المكونات: ")
                + e.Message + inventoryStatus;
        }
        finally
        {
            _refresh.IsEnabled = true;
        }
    }

    private void AddComponentRow(ComponentUpdateManager manager, ComponentUpdateAvailability item)
    {
        var panel = new StackPanel();
        var stateText = item.InstalledVersion is null
            ? Text("Not installed", "غير مثبت")
            : !item.Enabled ? Text("Disabled", "متوقف")
            : item.UpdateAvailable ? Text("Update available", "يتوفر تحديث")
            : Text("Up to date", "محدّث");
        var stateLabel = new TextBlock
        {
            Text = DisplayComponentName(item.Package.Id) + " — " + stateText,
            FontWeight = FontWeights.SemiBold,
            FontSize = 15,
            Foreground = item.UpdateAvailable ? Brushes.Gold
                : item.Enabled ? Brushes.LightGray : Brushes.Gray
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(
            stateLabel, "KOMOO.ComponentStatus." + item.Package.Id);
        panel.Children.Add(stateLabel);
        var description = DisplayComponentDescription(item.Package.Id);
        if (!string.IsNullOrWhiteSpace(description))
            panel.Children.Add(new TextBlock
            {
                Text = description,
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brushes.LightGray,
                Margin = new Thickness(0, 2, 0, 4)
            });
        panel.Children.Add(new TextBlock
        {
            Text = Text("Installed: ", "المثبت: ") + (item.InstalledVersion ?? "—")
                + "    " + Text("Available: ", "المتاح: ") + item.Package.Version
                + "    " + Text("Download: ", "حجم التنزيل: ") + item.Package.PackageSize.ToString("N0") + " bytes",
            Foreground = Brushes.LightGray,
            Margin = new Thickness(0, 4, 0, 4)
        });

        if (!string.IsNullOrWhiteSpace(item.Package.ReleaseNotes))
        {
            var releaseNotes = new Expander
            {
                Header = Text("What's new", "ما الجديد"),
                IsExpanded = false,
                Margin = new Thickness(0, 3, 0, 5),
                Content = new TextBlock
                {
                    Text = item.Package.ReleaseNotes,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(4, 4, 4, 4)
                }
            };
            System.Windows.Automation.AutomationProperties.SetAutomationId(
                releaseNotes, "KOMOO.ComponentReleaseNotes." + item.Package.Id);
            panel.Children.Add(releaseNotes);
        }

        var actions = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        var update = new Button
        {
            Content = Text("Update component", "تحديث المكوّن"),
            IsEnabled = item.UpdateAvailable,
            Margin = new Thickness(0, 0, 8, 0),
            Padding = new Thickness(10, 4, 10, 4)
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(
            update, "KOMOO.UpdateComponent." + item.Package.Id);
        update.Click += async (_, _) => await ApplyComponentAsync(item.Package.Id);
        actions.Children.Add(update);

        var toggle = new Button
        {
            Content = item.Enabled ? Text("Disable", "تعطيل") : Text("Enable", "تفعيل"),
            IsEnabled = item.InstalledVersion is not null,
            Margin = new Thickness(0, 0, 8, 0),
            Padding = new Thickness(10, 4, 10, 4)
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(
            toggle, "KOMOO.ToggleComponent." + item.Package.Id);
        toggle.Click += async (_, _) =>
        {
            toggle.IsEnabled = false;
            await ToggleComponentAsync(item.Package.Id, !item.Enabled);
        };
        actions.Children.Add(toggle);

        if (item.VersionHistory.Count > 0)
        {
            var history = new ComboBox
            {
                Width = 150,
                Margin = new Thickness(0, 0, 8, 0),
                ItemsSource = item.VersionHistory.Select(v => v.Version).ToArray(),
                SelectedItem = item.InstalledVersion
            };
            System.Windows.Automation.AutomationProperties.SetAutomationId(
                history, "KOMOO.ComponentVersionSelector." + item.Package.Id);
            actions.Children.Add(history);
            var rollback = new Button
            {
                Content = Text("Roll back", "رجوع لإصدار سابق"),
                IsEnabled = false,
                Padding = new Thickness(10, 4, 10, 4)
            };
            System.Windows.Automation.AutomationProperties.SetAutomationId(
                rollback, "KOMOO.RollbackComponent." + item.Package.Id);
            history.SelectionChanged += (_, _) =>
                rollback.IsEnabled = history.SelectedItem is string selected
                    && selected != item.InstalledVersion;
            rollback.Click += async (_, _) =>
            {
                if (history.SelectedItem is string selected)
                    await RollbackComponentAsync(item.Package.Id, selected);
            };
            actions.Children.Add(rollback);
        }

        panel.Children.Add(actions);
        var historyEntries = item.VersionHistory
            .Where(version => !string.IsNullOrWhiteSpace(version.ReleaseNotes))
            .ToArray();
        if (historyEntries.Length > 0)
        {
            var historyContent = new StackPanel();
            foreach (var version in historyEntries)
            {
                historyContent.Children.Add(new TextBlock
                {
                    Text = Text("Version ", "الإصدار ") + version.Version + ": " + version.ReleaseNotes,
                    Foreground = Brushes.LightGray,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(4, 3, 4, 0)
                });
            }
            var history = new Expander
            {
                Header = Text("Version history", "سجل الإصدارات"),
                IsExpanded = false,
                Margin = new Thickness(0, 3, 0, 0),
                Content = historyContent
            };
            System.Windows.Automation.AutomationProperties.SetAutomationId(
                history, "KOMOO.ComponentVersionHistory." + item.Package.Id);
            panel.Children.Add(history);
        }

        _componentList.Children.Add(new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(48, 75, 105)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 10),
            Child = panel
        });
    }

    private void AddLocalComponentRow(ComponentUpdateManager.InstalledComponentInfo item)
    {
        var panel = new StackPanel();
        var stateLabel = new TextBlock
        {
            Text = DisplayComponentName(item.Id) + " — "
                + (item.Enabled ? Text("Enabled", "مفعّل") : Text("Disabled", "متوقف")),
            FontWeight = FontWeights.SemiBold,
            FontSize = 15,
            Foreground = item.Enabled ? Brushes.LightGray : Brushes.Gray
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(
            stateLabel, "KOMOO.ComponentStatus." + item.Id);
        panel.Children.Add(stateLabel);

        var description = DisplayComponentDescription(item.Id);
        if (!string.IsNullOrWhiteSpace(description))
            panel.Children.Add(new TextBlock
            {
                Text = description,
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brushes.LightGray,
                Margin = new Thickness(0, 2, 0, 4)
            });

        panel.Children.Add(new TextBlock
        {
            Text = Text("Installed version: ", "الإصدار المثبت: ") + item.Version,
            Foreground = Brushes.LightGray,
            Margin = new Thickness(0, 4, 0, 4)
        });

        if (!string.IsNullOrWhiteSpace(item.ReleaseNotes))
            panel.Children.Add(new Expander
            {
                Header = Text("What's new in this version", "ما الجديد في هذا الإصدار"),
                IsExpanded = false,
                Content = new TextBlock { Text = item.ReleaseNotes, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4) }
            });

        var actions = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        var toggle = new Button
        {
            Content = item.Enabled ? Text("Disable", "تعطيل") : Text("Enable", "تفعيل"),
            IsEnabled = true,
            Margin = new Thickness(0, 0, 8, 0),
            Padding = new Thickness(10, 4, 10, 4)
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(toggle, "KOMOO.ToggleComponent." + item.Id);
        toggle.Click += async (_, _) =>
        {
            toggle.IsEnabled = false;
            await ToggleComponentAsync(item.Id, !item.Enabled);
        };
        actions.Children.Add(toggle);

        if (item.VersionHistory.Count > 0)
        {
            var history = new ComboBox
            {
                Width = 150,
                Margin = new Thickness(0, 0, 8, 0),
                ItemsSource = item.VersionHistory.Select(version => version.Version).ToArray(),
                SelectedItem = item.Version
            };
            System.Windows.Automation.AutomationProperties.SetAutomationId(history, "KOMOO.ComponentVersionSelector." + item.Id);
            actions.Children.Add(history);
            var rollback = new Button
            {
                Content = Text("Roll back", "رجوع لإصدار سابق"),
                IsEnabled = false,
                Padding = new Thickness(10, 4, 10, 4)
            };
            System.Windows.Automation.AutomationProperties.SetAutomationId(rollback, "KOMOO.RollbackComponent." + item.Id);
            history.SelectionChanged += (_, _) =>
                rollback.IsEnabled = history.SelectedItem is string selected && selected != item.Version;
            rollback.Click += async (_, _) =>
            {
                if (history.SelectedItem is string selected)
                    await RollbackComponentAsync(item.Id, selected);
            };
            actions.Children.Add(rollback);
        }

        panel.Children.Add(actions);
        _componentList.Children.Add(new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(48, 75, 105)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 10),
            Child = panel
        });
    }

    private string DisplayComponentName(string id) => id.ToLowerInvariant() switch
    {
        "adblock" => Text("Ad & tracker blocker (uBlock Origin Lite)", "مانع الإعلانات والتتبع (uBlock Origin Lite)"),
        "shortcuts" => Text("Home page shortcuts", "اختصارات الصفحة الرئيسية"),
        "homepage" => Text("Home page content", "محتوى الصفحة الرئيسية"),
        _ => id
    };

    private string DisplayComponentDescription(string id) => id.ToLowerInvariant() switch
    {
        "adblock" => Text(
            "uBlock Origin Lite is a lightweight content filter that blocks many ads, trackers and unwanted requests. Some sites may need an exception.",
            "uBlock Origin Lite أداة خفيفة لفلترة المحتوى وحجب كثير من الإعلانات وأدوات التتبع والطلبات غير المرغوبة. قد تحتاج بعض المواقع إلى استثناء."),
        "shortcuts" => Text(
            "Quick links shown on the KOMOO home page. You can edit the shortcuts without reinstalling the browser.",
            "روابط سريعة تظهر في الصفحة الرئيسية لـKOMOO ويمكن تعديلها دون إعادة تثبيت المتصفح."),
        "homepage" => Text(
            "Bilingual home page text and content, managed separately from the browser executable.",
            "نصوص ومحتوى الصفحة الرئيسية باللغتين، وتُدار بشكل مستقل عن ملف تشغيل المتصفح."),
        _ => ""
    };

    private async Task ToggleComponentAsync(string componentId, bool enabled)
    {
        string outcome;
        try
        {
            await ComponentUpdateManager.SetComponentEnabledAsync(
                _componentsRoot, componentId, enabled);
            outcome = !ComponentRuntimeRegistry.IsRegistered(componentId)
                ? Text("State saved; no live runtime adapter is registered, so the change applies when the component next loads or the app restarts: ",
                    "تم حفظ الحالة؛ لا يوجد محوّل تشغيل مباشر، لذلك سيُطبّق التغيير عند تحميل المكوّن مجددًا أو إعادة تشغيل البرنامج: ") + componentId
                : enabled
                    ? Text("Component enabled in the running app: ", "تم تفعيل المكوّن مباشرة: ") + componentId
                    : Text("Component disabled in the running app; installed files and data were preserved: ",
                        "تم تعطيل المكوّن مباشرة مع الاحتفاظ بملفاته وبياناته: ") + componentId;
        }
        catch (Exception e)
        {
            outcome = Text("Component state change failed; recovery was attempted: ",
                "فشل تغيير حالة المكوّن وتمت محاولة استعادة الحالة السابقة: ") + e.Message;
        }
        await RefreshAsync();
        _status.Text = outcome;
    }

    private async Task RollbackComponentAsync(string componentId, string targetVersion)
    {
        string outcome;
        try
        {
            await ComponentUpdateManager.RollbackComponentAsync(
                _componentsRoot, componentId, targetVersion, _appVersion);
            outcome = !ComponentRuntimeRegistry.IsRegistered(componentId)
                ? Text("Rollback saved; runtime reload will occur when the component next loads or the app restarts: ",
                    "تم حفظ الرجوع؛ سيُعاد تحميل المكوّن عند استخدامه مجددًا أو إعادة التشغيل: ") + targetVersion
                : Text("Rolled back and applied in the running app: ", "تم الرجوع للإصدار السابق وتفعيله مباشرة: ") + targetVersion;
        }
        catch (Exception e)
        {
            outcome = Text("Rollback failed; recovery was attempted: ",
                "فشل الرجوع وتمت محاولة استعادة الإصدار السابق: ") + e.Message;
        }
        await RefreshAsync();
        _status.Text = outcome;
    }

    private async Task ApplyComponentAsync(string componentId)
    {
        string? outcome = null;
        try
        {
            _status.Text = Text("Updating ", "جارٍ تحديث ") + componentId + "…";
            _refresh.IsEnabled = false;
            var signature = await DownloadSignatureAsync(_signatureUri!);
            var manager = new ComponentUpdateManager(Http);
            var results = await manager.ApplyComponentAsync(
                _manifestUri!, signature, _publicKeyPem!, _appVersion, _componentsRoot, componentId);
            if (results.Count > 0)
            {
                var bytes = results.Sum(result => result.DownloadedBytes);
                outcome = Text("Updated ", "تم تحديث ") + componentId + Text("; downloaded ", "؛ حجم التنزيل ")
                    + bytes.ToString("N0") + Text(" bytes.", " بايت.")
                    + (ComponentRuntimeRegistry.IsRegistered(componentId)
                        ? ""
                        : Text(" Runtime will reload on next use/restart.", " سيُعاد تحميل التشغيل عند الاستخدام التالي أو إعادة التشغيل."));
            }
            else
            {
                outcome = Text("No component payload was needed; the installed version is already current.", "لم تكن هناك حاجة لتنزيل حزمة؛ الإصدار المثبت محدّث بالفعل.");
            }
        }
        catch (Exception e)
        {
            outcome = Text("Update failed; recovery was attempted: ",
                "فشل التحديث وتمت محاولة استعادة حالة المكوّن السابقة: ") + e.Message;
        }
        finally
        {
            _refresh.IsEnabled = true;
            await RefreshAsync();
            if (outcome is not null) _status.Text = outcome;
        }
    }

    private static async Task<string> DownloadSignatureAsync(Uri uri)
    {
        if (uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidDataException("Component signature URL must use HTTPS.");
        using var response = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        if (response.RequestMessage?.RequestUri is Uri finalUri && finalUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidDataException("Component signature redirect must remain on HTTPS.");
        if (response.Content.Headers.ContentLength is long length && length > 16 * 1024)
            throw new InvalidDataException("Component signature exceeds the allowed size.");
        await using var input = await response.Content.ReadAsStreamAsync();
        using var output = new MemoryStream();
        var buffer = new byte[4096];
        while (true)
        {
            var read = await input.ReadAsync(buffer);
            if (read == 0) break;
            if (output.Length + read > 16 * 1024)
                throw new InvalidDataException("Component signature exceeds the allowed size.");
            output.Write(buffer, 0, read);
        }
        return System.Text.Encoding.ASCII.GetString(output.ToArray()).Trim();
    }
}
