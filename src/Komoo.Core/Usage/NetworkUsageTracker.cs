namespace Komoo.Core.Usage;

/// <summary>
/// Correlates WebView2 Network-domain events with completed transfers. It stores only
/// normalized host names and byte counts; full URLs, query strings and headers are discarded.
/// All methods must be called on one serialized thread (the UI dispatcher).
/// </summary>
public sealed class NetworkUsageTracker
{
    private readonly UsageLedger _ledger;
    private readonly Dictionary<string, PendingRequest> _pending = new(StringComparer.Ordinal);

    public NetworkUsageTracker(UsageLedger ledger) =>
        _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));

    public int PendingCount => _pending.Count;

    public void RequestStarted(Guid tabId, string requestId, string url)
    {
        if (tabId == Guid.Empty || string.IsNullOrWhiteSpace(requestId)) return;
        var key = Key(tabId, requestId);
        if (!TryGetHost(url, out var host))
        {
            _pending.Remove(key);
            return;
        }

        // A redirect reuses the CDP request id. Keep the latest destination host and
        // count the completed request once; redirect response overhead is excluded.
        _pending[key] = new PendingRequest(tabId, host);
    }

    public void ResponseReceived(
        Guid tabId,
        string requestId,
        string url,
        bool fromDiskCache,
        bool fromServiceWorker,
        bool fromPrefetchCache = false)
    {
        if (tabId == Guid.Empty || string.IsNullOrWhiteSpace(requestId)) return;
        var key = Key(tabId, requestId);
        if (!_pending.TryGetValue(key, out var pending))
        {
            if (!TryGetHost(url, out var responseHost)) return;
            pending = new PendingRequest(tabId, responseHost);
        }
        else if (TryGetHost(url, out var responseHost))
        {
            pending.Host = responseHost;
        }

        pending.FromCache |= fromDiskCache || fromServiceWorker || fromPrefetchCache;
        _pending[key] = pending;
    }

    public void RequestServedFromCache(Guid tabId, string requestId)
    {
        if (_pending.TryGetValue(Key(tabId, requestId), out var pending))
            pending.FromCache = true;
    }

    public bool LoadingFinished(Guid tabId, string requestId, long encodedDataLength, DateTime localTime)
    {
        if (!_pending.Remove(Key(tabId, requestId), out var pending)) return false;
        return _ledger.Record(Key(tabId, requestId), pending.Host, encodedDataLength, pending.FromCache, localTime);
    }

    public void LoadingFailed(Guid tabId, string requestId) =>
        _pending.Remove(Key(tabId, requestId));

    public void ClearTab(Guid tabId)
    {
        foreach (var key in _pending.Where(pair => pair.Value.TabId == tabId).Select(pair => pair.Key).ToArray())
            _pending.Remove(key);
    }

    public void ClearAll() => _pending.Clear();

    public static bool TryGetHost(string? url, out string host)
    {
        host = "";
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return false;
        try
        {
            host = uri.IdnHost.ToLowerInvariant();
            return !string.IsNullOrWhiteSpace(host);
        }
        catch (UriFormatException)
        {
            return false;
        }
    }

    private static string Key(Guid tabId, string requestId) => $"{tabId:N}:{requestId}";

    private sealed class PendingRequest(Guid tabId, string host)
    {
        public Guid TabId { get; } = tabId;
        public string Host { get; set; } = host;
        public bool FromCache { get; set; }
    }
}
