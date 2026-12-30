namespace Komoo.Core.Usage;

/// <summary>
/// Converts WebView2 Network-domain events into per-host byte totals. It retains only host names,
/// never full URLs, query strings, headers, cookies, or request bodies.
/// Call all methods from one serialized context (KOMOO's UI dispatcher).
/// </summary>
public sealed class NetworkUsageTracker(UsageLedger ledger)
{
    private const int MaxPendingRequests = 4000;
    private readonly Dictionary<string, Pending> _pending = new(StringComparer.Ordinal);
    private readonly LinkedList<string> _order = new();
    private long _sequence;

    public int PendingCount => _pending.Count;

    public bool RequestStarted(Guid tabId, string requestId, string url)
    {
        if (string.IsNullOrWhiteSpace(requestId) || !TryHost(url, out var host)) return false;
        var key = Key(tabId, requestId);
        Remove(key);
        var node = _order.AddLast(key);
        // CDP reuses requestId across redirects. Give every redirect hop its own
        // ledger ID so the completed redirect and final response are both counted.
        var ledgerId = key + ":" + (++_sequence).ToString(System.Globalization.CultureInfo.InvariantCulture);
        _pending[key] = new Pending(host, false, node, ledgerId);
        while (_pending.Count > MaxPendingRequests && _order.First is { } oldest)
            Remove(oldest.Value);
        return true;
    }

    public void ResponseReceived(Guid tabId, string requestId, string url, bool fromDiskCache, bool fromServiceWorker)
    {
        if (!_pending.TryGetValue(Key(tabId, requestId), out var pending)) return;
        if (TryHost(url, out var host)) pending.Host = host;
        pending.FromCache |= fromDiskCache || fromServiceWorker;
    }

    public void RequestServedFromCache(Guid tabId, string requestId)
    {
        if (_pending.TryGetValue(Key(tabId, requestId), out var pending))
            pending.FromCache = true;
    }

    public bool LoadingFinished(Guid tabId, string requestId, long encodedDataLength, DateTime localTime)
    {
        var key = Key(tabId, requestId);
        if (!_pending.TryGetValue(key, out var pending)) return false;
        Remove(key);
        return ledger.Record(pending.LedgerId, pending.Host, encodedDataLength, pending.FromCache, localTime);
    }

    public bool LoadingFailed(Guid tabId, string requestId) => Remove(Key(tabId, requestId));

    public void ClearTab(Guid tabId)
    {
        var prefix = tabId.ToString("N") + ":";
        foreach (var key in _pending.Keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal)).ToArray())
            Remove(key);
    }

    private bool Remove(string key)
    {
        if (!_pending.Remove(key, out var pending)) return false;
        _order.Remove(pending.Node);
        return true;
    }

    private static string Key(Guid tabId, string requestId) => tabId.ToString("N") + ":" + requestId;

    private static bool TryHost(string url, out string host)
    {
        host = "";
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return false;
        try
        {
            host = uri.IdnHost.ToLowerInvariant();
            return host.Length > 0;
        }
        catch (UriFormatException) { return false; }
    }

    private sealed class Pending(string host, bool fromCache, LinkedListNode<string> node, string ledgerId)
    {
        public string Host { get; set; } = host;
        public bool FromCache { get; set; } = fromCache;
        public LinkedListNode<string> Node { get; } = node;
        public string LedgerId { get; } = ledgerId;
    }
}
