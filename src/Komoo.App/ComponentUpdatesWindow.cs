using System.IO;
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
        Func<Task> installCoreUpdate)
    {
        _appVersion = appVersion;
        _componentsRoot = componentsRoot;
        _language = language == "ar" ? "ar" : "en";
        _manifestUri = manifestUri;
        _signatureUri = signatureUri;
        _publicKeyPem = publicKeyPem;
        _checkCoreUpdate = checkCoreUpdate;
        _installCoreUpdate = installCoreUpdate;

        Title = _language == "ar" ? "تحديثات KOMOO" : "KOMOO Updates";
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
        header.Children.Add(new TextBlock
        {
            Text = _language == "ar" ? "تحديثات البرنامج والمكونات" : "Application and component updates",
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 12)
        });

        var corePanel = new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(48, 75, 105)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 12)
        };
        var coreStack = new StackPanel();
        coreStack.Children.Add(new TextBlock
        {
            Text = _language == "ar" ? "تحديث التطبيق الأساسي" : "Full Application / Core Update",
            FontWeight = FontWeights.SemiBold,
            FontSize = 16
        });
        coreStack.Children.Add(new TextBlock
        {
            Text = (_language == "ar" ? "الإصدار المثبت: " : "Installed version: ") + _appVersion,
            Margin = new Thickness(0, 5, 0, 8),
            Foreground = Brushes.LightGray
        });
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
        coreStack.Children.Add(_coreUpdate);
        coreStack.Children.Add(_coreStatus);
        coreStack.Children.Add(_coreInstall);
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
            _status.Text = Text(
                "Component updates are not enabled yet: the signed feed and pinned production public key have not been configured. Core updates remain available above.",
                "تحديث المكونات غير مفعّل بعد: لم يتم إعداد مصدر التحديث ومفتاح التوقيع العام المثبّت. تحديث التطبيق الأساسي متاح بالأعلى.");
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
            _status.Text = Text("Component update check failed: ", "فشل فحص تحديث المكونات: ") + e.Message;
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
        panel.Children.Add(new TextBlock
        {
            Text = item.Package.Id + " — " + stateText,
            FontWeight = FontWeights.SemiBold,
            FontSize = 15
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
            panel.Children.Add(new TextBlock
            {
                Text = Text("What's new: ", "ما الجديد: ") + item.Package.ReleaseNotes,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 6)
            });

        var actions = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        var update = new Button
        {
            Content = Text("Update component", "تحديث المكوّن"),
            IsEnabled = item.UpdateAvailable,
            Margin = new Thickness(0, 0, 8, 0),
            Padding = new Thickness(10, 4, 10, 4)
        };
        update.Click += async (_, _) => await ApplyComponentAsync(item.Package.Id);
        actions.Children.Add(update);

        var toggle = new Button
        {
            Content = item.Enabled ? Text("Disable", "تعطيل") : Text("Enable", "تفعيل"),
            IsEnabled = item.InstalledVersion is not null,
            Margin = new Thickness(0, 0, 8, 0),
            Padding = new Thickness(10, 4, 10, 4)
        };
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
            actions.Children.Add(history);
            var rollback = new Button
            {
                Content = Text("Roll back", "رجوع لإصدار سابق"),
                IsEnabled = false,
                Padding = new Thickness(10, 4, 10, 4)
            };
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
        foreach (var version in item.VersionHistory)
        {
            if (string.IsNullOrWhiteSpace(version.ReleaseNotes)) continue;
            panel.Children.Add(new TextBlock
            {
                Text = Text("Version ", "الإصدار ") + version.Version + ": " + version.ReleaseNotes,
                Foreground = Brushes.LightGray,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 3, 4, 0)
            });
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

    private async Task ToggleComponentAsync(string componentId, bool enabled)
    {
        var before = ComponentUpdateManager.GetComponentState(_componentsRoot, componentId);
        var previousDirectory = ComponentUpdateManager.GetActiveComponentDirectory(_componentsRoot, componentId);
        try
        {
            await ComponentUpdateManager.SetComponentEnabledAsync(_componentsRoot, componentId, enabled);
            var activeDirectory = enabled
                ? ComponentUpdateManager.GetActiveComponentDirectory(_componentsRoot, componentId)
                : null;
            var handled = await ComponentRuntimeRegistry.ApplyAsync(componentId, enabled, activeDirectory);
            _status.Text = !handled
                ? Text("State saved; no live runtime adapter is registered, so the change applies when the component next loads or the app restarts: ",
                    "تم حفظ الحالة؛ لا يوجد محوّل تشغيل مباشر، لذلك سيُطبّق التغيير عند تحميل المكوّن مجددًا أو إعادة تشغيل البرنامج: ") + componentId
                : enabled
                    ? Text("Component enabled in the running app: ", "تم تفعيل المكوّن مباشرة: ") + componentId
                    : Text("Component disabled in the running app; installed files and data were preserved: ",
                        "تم تعطيل المكوّن مباشرة مع الاحتفاظ بملفاته وبياناته: ") + componentId;
        }
        catch (Exception e)
        {
            try
            {
                ComponentUpdateManager.SetComponentEnabled(_componentsRoot, componentId, before.Enabled);
                await ComponentRuntimeRegistry.ApplyAsync(componentId, before.Enabled,
                    before.Enabled ? previousDirectory : null);
            }
            catch (Exception rollbackError)
            {
                _status.Text = Text("State change failed and runtime restoration also failed: ",
                    "فشل تغيير الحالة وفشلت استعادة حالة التشغيل أيضًا: ") + rollbackError.Message;
                await RefreshAsync();
                return;
            }
            _status.Text = Text("Component state change failed; the previous state was restored: ",
                "فشل تغيير حالة المكوّن وتمت استعادة الحالة السابقة: ") + e.Message;
        }
        await RefreshAsync();
    }

    private async Task RollbackComponentAsync(string componentId, string targetVersion)
    {
        var before = ComponentUpdateManager.GetComponentState(_componentsRoot, componentId);
        var previousDirectory = ComponentUpdateManager.GetActiveComponentDirectory(_componentsRoot, componentId);
        if (before.ActiveVersion is null) return;
        try
        {
            ComponentUpdateManager.RollbackComponent(
                _componentsRoot, componentId, targetVersion, _appVersion);
            var after = ComponentUpdateManager.GetComponentState(_componentsRoot, componentId);
            var activeDirectory = after.Enabled
                ? ComponentUpdateManager.GetActiveComponentDirectory(_componentsRoot, componentId)
                : null;
            var handled = await ComponentRuntimeRegistry.ApplyAsync(componentId, after.Enabled, activeDirectory);
            _status.Text = handled
                ? Text("Rolled back and applied in the running app: ", "تم الرجوع للإصدار السابق وتفعيله مباشرة: ") + targetVersion
                : Text("Rollback saved; runtime reload will occur when the component next loads or the app restarts: ",
                    "تم حفظ الرجوع؛ سيُعاد تحميل المكوّن عند استخدامه مجددًا أو إعادة تشغيل البرنامج: ") + targetVersion;
        }
        catch (Exception e)
        {
            try
            {
                ComponentUpdateManager.RollbackComponent(
                    _componentsRoot, componentId, before.ActiveVersion, _appVersion);
                await ComponentRuntimeRegistry.ApplyAsync(componentId, before.Enabled,
                    before.Enabled ? previousDirectory : null);
            }
            catch (Exception rollbackError)
            {
                _status.Text = Text("Rollback failed and the previous runtime could not be restored: ",
                    "فشل الرجوع وتعذرت استعادة حالة التشغيل السابقة: ") + rollbackError.Message;
                await RefreshAsync();
                return;
            }
            _status.Text = Text("Rollback failed; the previous version was restored: ",
                "فشل الرجوع وتمت استعادة الإصدار السابق: ") + e.Message;
        }
        await RefreshAsync();
    }

    private async Task ApplyComponentAsync(string componentId)
    {
        string? outcome = null;
        var before = ComponentUpdateManager.GetComponentState(_componentsRoot, componentId);
        var previousDirectory = ComponentUpdateManager.GetActiveComponentDirectory(_componentsRoot, componentId);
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
                var after = ComponentUpdateManager.GetComponentState(_componentsRoot, componentId);
                var activeDirectory = after.Enabled
                    ? ComponentUpdateManager.GetActiveComponentDirectory(_componentsRoot, componentId)
                    : null;
                var handled = await ComponentRuntimeRegistry.ApplyAsync(componentId, after.Enabled, activeDirectory);
                var bytes = results.Sum(result => result.DownloadedBytes);
                outcome = Text("Updated ", "تم تحديث ") + componentId + Text("; downloaded ", "؛ حجم التنزيل ")
                    + bytes.ToString("N0") + Text(" bytes.", " بايت.")
                    + (handled ? "" : Text(" Runtime will reload on next use/restart.", " سيُعاد تحميل التشغيل عند الاستخدام التالي أو إعادة التشغيل."));
            }
            else
            {
                outcome = Text("No component payload was needed; the installed version is already current.", "لم تكن هناك حاجة لتنزيل حزمة؛ الإصدار المثبت محدّث بالفعل.");
            }
        }
        catch (Exception e)
        {
            try
            {
                var current = ComponentUpdateManager.GetComponentState(_componentsRoot, componentId);
                if (before.ActiveVersion is not null && current.ActiveVersion != before.ActiveVersion)
                    ComponentUpdateManager.RollbackComponent(_componentsRoot, componentId, before.ActiveVersion, _appVersion);
                else if (before.ActiveVersion is null && current.ActiveVersion is not null)
                    ComponentUpdateManager.SetComponentEnabled(_componentsRoot, componentId, false);
                await ComponentRuntimeRegistry.ApplyAsync(componentId, before.Enabled,
                    before.Enabled ? previousDirectory : null);
            }
            catch (Exception rollbackError)
            {
                outcome = Text("Update failed and recovery also failed: ", "فشل التحديث وفشلت الاستعادة أيضًا: ") + rollbackError.Message;
            }
            outcome ??= Text("Update failed; previous component state was restored: ", "فشل التحديث وتمت استعادة حالة المكوّن السابقة: ") + e.Message;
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
