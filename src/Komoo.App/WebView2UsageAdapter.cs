using System.Text.Json;
using System.Windows.Threading;
using Komoo.Core.Usage;
using Microsoft.Web.WebView2.Core;

namespace Komoo.App;

/// <summary>Adapts WebView2 CDP Network events to the local per-host usage tracker.</summary>
internal sealed class WebView2UsageAdapter : IDisposable
{
    private readonly CoreWebView2 _core;
    private readonly Dispatcher _dispatcher;
    private readonly Guid _tabId;
    private readonly NetworkUsageTracker _tracker;
    private readonly Action _usageRecorded;
    private readonly List<(CoreWebView2DevToolsProtocolEventReceiver Receiver, EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> Handler)> _receivers = [];
    private bool _disposed;

    public WebView2UsageAdapter(CoreWebView2 core, Dispatcher dispatcher, Guid tabId,
        NetworkUsageTracker tracker, Action usageRecorded)
    {
        _core = core;
        _dispatcher = dispatcher;
        _tabId = tabId;
        _tracker = tracker;
        _usageRecorded = usageRecorded;
    }

    public async Task AttachAsync()
    {
        foreach (var name in new[]
        {
            "Network.requestWillBeSent",
            "Network.responseReceived",
            "Network.requestServedFromCache",
            "Network.loadingFinished",
            "Network.loadingFailed"
        })
        {
            var receiver = _core.GetDevToolsProtocolEventReceiver(name);
            EventHandler<CoreWebView2DevToolsProtocolEventReceivedEventArgs> handler =
                (_, args) => OnEvent(name, args.ParameterObjectAsJson);
            receiver.DevToolsProtocolEventReceived += handler;
            _receivers.Add((receiver, handler));
        }

        await _core.CallDevToolsProtocolMethodAsync("Network.enable", "{}");
    }

    private void OnEvent(string name, string json)
    {
        if (_disposed || _dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished) return;
        _dispatcher.BeginInvoke(new Action(() =>
        {
            if (_disposed) return;
            try
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;
                var requestId = String(root, "requestId");
                if (string.IsNullOrWhiteSpace(requestId)) return;

                switch (name)
                {
                    case "Network.requestWillBeSent":
                    {
                        if (root.TryGetProperty("redirectResponse", out var redirect))
                        {
                            var redirectUrl = String(redirect, "url");
                            var cached = Bool(redirect, "fromDiskCache") || Bool(redirect, "fromServiceWorker");
                            _tracker.ResponseReceived(_tabId, requestId, redirectUrl, cached, false);
                            var redirectBytes = Number(redirect, "encodedDataLength");
                            if (redirectBytes > 0)
                            {
                                if (_tracker.LoadingFinished(_tabId, requestId, redirectBytes, DateTime.Now))
                                    _usageRecorded();
                            }
                            else
                                _tracker.LoadingFailed(_tabId, requestId);
                        }
                        if (root.TryGetProperty("request", out var request))
                            _tracker.RequestStarted(_tabId, requestId, String(request, "url"));
                        break;
                    }
                    case "Network.responseReceived":
                    {
                        if (root.TryGetProperty("response", out var response))
                            _tracker.ResponseReceived(_tabId, requestId, String(response, "url"),
                                Bool(response, "fromDiskCache"), Bool(response, "fromServiceWorker") || Bool(response, "fromPrefetchCache"));
                        break;
                    }
                    case "Network.requestServedFromCache":
                        _tracker.RequestServedFromCache(_tabId, requestId);
                        break;
                    case "Network.loadingFinished":
                        if (_tracker.LoadingFinished(_tabId, requestId, Number(root, "encodedDataLength"), DateTime.Now))
                            _usageRecorded();
                        break;
                    case "Network.loadingFailed":
                        _tracker.LoadingFailed(_tabId, requestId);
                        break;
                }
            }
            catch (JsonException) { }
            catch (InvalidOperationException) { }
        }));
    }

    private static string String(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? "" : "";

    private static bool Bool(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    private static long Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.TryGetDouble(out var number)
            && double.IsFinite(number) && number > 0 && number <= long.MaxValue
            ? (long)Math.Round(number) : 0;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var (receiver, handler) in _receivers)
            receiver.DevToolsProtocolEventReceived -= handler;
        _receivers.Clear();
        _tracker.ClearTab(_tabId);
    }
}
