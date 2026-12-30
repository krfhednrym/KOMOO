using System.Text.Json;

namespace Komoo.Core.Usage;

/// <summary>
/// Turns DevTools "Network.*" events into ledger records. Only the host name is kept: no paths,
/// query strings, headers or bodies. Call from one thread.
/// Limit: traffic of cross-origin frames and workers that do not report to the page is not seen,
/// so totals are "what KOMOO observed", not the router's figure.
/// </summary>
public sealed class NetworkUsageTracker(UsageLedger ledger, Func<DateTime>? clock = null)
{
    private const int MaximumPending = 2000;
    private readonly Func<DateTime> _clock = clock ?? (() => DateTime.Now);
    private readonly Dictionary<(string Tab, string Id), Pending> _pending = [];
    private readonly Queue<(string, string)> _order = [];

    private sealed class Pending
    {
        public required string Host;
        public bool Cached;
        public int Hop;
    }

    public int PendingCount => _pending.Count;

    public void Handle(string tabId, string eventName, string parametersJson)
    {
        try
        {
            using var document = JsonDocument.Parse(parametersJson);
            var data = document.RootElement;
            if (Text(data, "requestId") is not { Length: > 0 } id) return;
            var key = (tabId, id);
            switch (eventName)
            {
                case "Network.requestWillBeSent": Started(key, data); break;
                case "Network.requestServedFromCache":
                    if (_pending.TryGetValue(key, out var cached)) cached.Cached = true;
                    break;
                case "Network.responseReceived":
                    if (_pending.TryGetValue(key, out var seen) && data.TryGetProperty("response", out var response))
                    {
                        seen.Cached |= FromCache(response);
                        if (Host(Text(response, "url")) is { } host) seen.Host = host;
                    }
                    break;
                case "Network.loadingFinished":
                    if (_pending.Remove(key, out var done)) Count(key, done, data);
                    break;
                case "Network.loadingFailed": _pending.Remove(key); break;
            }
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException) { } // a bad event never stops browsing
    }

    public void CloseTab(string tabId)
    {
        foreach (var key in _pending.Keys.Where(k => k.Tab == tabId).ToArray()) _pending.Remove(key);
    }

    private void Started((string, string) key, JsonElement data)
    {
        var hop = 0;
        if (_pending.TryGetValue(key, out var previous))
        {
            hop = previous.Hop + 1;
            // The same id again means a redirect: the finished hop reports its own size.
            if (data.TryGetProperty("redirectResponse", out var redirect))
            {
                previous.Cached |= FromCache(redirect);
                Count(key, previous, redirect);
            }
            _pending.Remove(key);
        }
        if (!data.TryGetProperty("request", out var request) || Host(Text(request, "url")) is not { } host) return;
        _pending[key] = new Pending { Host = host, Hop = hop };
        _order.Enqueue(key);
        // Requests that never finish must not grow memory without limit.
        while (_order.Count > MaximumPending) _pending.Remove(_order.Dequeue());
    }

    private void Count((string Tab, string Id) key, Pending request, JsonElement data)
    {
        if (!data.TryGetProperty("encodedDataLength", out var length) || !length.TryGetDouble(out var bytes)
            || !double.IsFinite(bytes) || bytes <= 0 || bytes > 1e13) return;
        ledger.Record($"{key.Tab}:{key.Id}:{request.Hop}", request.Host, (long)bytes, request.Cached, _clock());
    }

    private static bool FromCache(JsonElement response) =>
        Flag(response, "fromDiskCache") || Flag(response, "fromServiceWorker") || Flag(response, "fromPrefetchCache");

    private static bool Flag(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static string? Host(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "ws" or "wss"
            ? uri.IdnHost.ToLowerInvariant() : null;
}
