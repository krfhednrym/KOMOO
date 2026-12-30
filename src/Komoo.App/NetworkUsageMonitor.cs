using System.Text.Json;
using System.Windows.Threading;
using Komoo.Core.Usage;
using Microsoft.Web.WebView2.Core;

namespace Komoo.App;

/// <summary>
/// Adapts WebView2's Network CDP events to the shared usage ledger. Event processing,
/// ledger mutation and periodic writes are serialized on the WPF dispatcher.
/// </summary>
public sealed class NetworkUsageMonitor : IDisposable
{
    private static readonly string[] EventNames =
    [
        "Network.requestWillBeSent",
        "Network.responseReceived",
        "Network.requestServedFromCache",
        "Network.loadingFinished",
        "Network.loadingFailed"
    ];

    private readonly UsageLedger _ledger;
    private readonly NetworkUsageTracker _tracker;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _saveTimer;
    private readonly Dictionary<Guid, List<Subscription>> _subscriptions = [];
    private bool _dirty;
    private bool _disposed;
    private DateTime _lastSaveFailureLoggedUtc;

    public UsageLedger Ledger => _ledger;
    public event Action<string>? Diagnostic;

    public NetworkUsageMonitor(string dataFolder, Dispatcher dispatcher)
    {
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _ledger = new UsageLedger(Path.Combine(dataFolder, "usage", "usage.json"));
        _tracker = new NetworkUsageTracker(_ledger);
        _saveTimer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
        {
            Interval = TimeSpan.FromSeconds(4)
        };
        _saveTimer.Tick += (_, _) => SaveIfDirty();
        _saveTimer.Start();
        if (!_ledger.CanSave)
            Diagnostic?.Invoke("Usage history exists but cannot be read safely; collection is in-memory only.");
    }

    public async Task AttachAsync(Guid tabId, CoreWebView2 core)
    {
        if (_disposed || tabId == Guid.Empty || _subscriptions.ContainsKey(tabId)) return;
        var subscriptions = new List<Subscription>();
        try
        {
            foreach (var eventName in EventNames)
            {
                var receiver = core.GetDevToolsProtocolEventReceiver(eventName);
                EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> handler = (_, args) =>
                {
                    var json = args.ParameterObjectAsJson;
                    if (_dispatcher.CheckAccess()) HandleEvent(tabId, eventName, json);
                    else _dispatcher.BeginInvoke(() => HandleEvent(tabId, eventName, json));
                };
                receiver.DevToolsProtocolEventReceived += handler;
                subscriptions.Add(new Subscription(receiver, handler));
            }

            _subscriptions.Add(tabId, subscriptions);
            await core.CallDevToolsProtocolMethodAsync("Network.enable", "{}");
        }
        catch (Exception e)
        {
            foreach (var subscription in subscriptions)
                subscription.Receiver.DevToolsProtocolEventReceived -= subscription.Handler;
            _subscriptions.Remove(tabId);
            Diagnostic?.Invoke($"Could not enable network usage tracking for tab {tabId}: {e.Message}");
        }
    }

    public void Detach(Guid tabId)
    {
        if (_subscriptions.Remove(tabId, out var subscriptions))
        {
            foreach (var subscription in subscriptions)
            {
                try { subscription.Receiver.DevToolsProtocolEventReceived -= subscription.Handler; }
                catch (Exception) { }
            }
        }
        _tracker.ClearTab(tabId);
    }

    public bool Clear()
    {
        if (_disposed) return false;
        _tracker.ClearAll();
        _ledger.Clear();
        _dirty = true;
        return SaveNow();
    }

    public bool SaveNow()
    {
        if (!_dirty) return true;
        if (!_ledger.Save())
        {
            LogSaveFailure();
            return false;
        }
        _dirty = false;
        return true;
    }

    private void SaveIfDirty()
    {
        if (_dirty) SaveNow();
    }

    private void HandleEvent(Guid tabId, string eventName, string json)
    {
        if (_disposed) return;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var requestId = String(root, "requestId");
            if (string.IsNullOrWhiteSpace(requestId)) return;

            switch (eventName)
            {
                case "Network.requestWillBeSent":
                    if (root.TryGetProperty("request", out var request))
                        _tracker.RequestStarted(tabId, requestId, String(request, "url"));
                    break;

                case "Network.responseReceived":
                    if (root.TryGetProperty("response", out var response))
                    {
                        _tracker.ResponseReceived(
                            tabId,
                            requestId,
                            String(response, "url"),
                            Bool(response, "fromDiskCache"),
                            Bool(response, "fromServiceWorker"),
                            Bool(response, "fromPrefetchCache"));
                    }
                    break;

                case "Network.requestServedFromCache":
                    _tracker.RequestServedFromCache(tabId, requestId);
                    break;

                case "Network.loadingFinished":
                    if (root.TryGetProperty("encodedDataLength", out var lengthValue)
                        && lengthValue.TryGetDouble(out var length)
                        && double.IsFinite(length) && length > 0 && length <= long.MaxValue)
                    {
                        var bytes = (long)Math.Round(length, MidpointRounding.AwayFromZero);
                        if (_tracker.LoadingFinished(tabId, requestId, bytes, DateTime.Now))
                            _dirty = true;
                    }
                    else
                    {
                        _tracker.LoadingFinished(tabId, requestId, 0, DateTime.Now);
                    }
                    break;

                case "Network.loadingFailed":
                    _tracker.LoadingFailed(tabId, requestId);
                    break;
            }
        }
        catch (JsonException e)
        {
            Diagnostic?.Invoke($"Ignored malformed WebView2 network event: {e.Message}");
        }
        catch (Exception e)
        {
            Diagnostic?.Invoke($"Usage tracking event failed ({eventName}): {e.Message}");
        }
    }

    private void LogSaveFailure()
    {
        if (DateTime.UtcNow - _lastSaveFailureLoggedUtc < TimeSpan.FromMinutes(1)) return;
        _lastSaveFailureLoggedUtc = DateTime.UtcNow;
        Diagnostic?.Invoke("Usage history could not be saved; the current in-memory totals are retained and will be retried.");
    }

    private static string String(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? "" : "";

    private static bool Bool(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.True;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _saveTimer.Stop();
        foreach (var tabId in _subscriptions.Keys.ToArray()) Detach(tabId);
        if (_dirty && !_ledger.Save()) LogSaveFailure();
    }

    private sealed record Subscription(
        CoreWebView2DevToolsProtocolEventReceiver Receiver,
        EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> Handler);
}
