namespace Komoo.Core;

public sealed class BrowserSessionManager
{
    private readonly BrowserStateStore _store;
    public BrowserState State { get; }

    public BrowserSessionManager(BrowserStateStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        State = store.Load();
    }

    public BrowserTabState? OpenTab(string url = "about:blank", string title = "New tab")
    {
        if (State.Tabs.Count >= 30 || !IsAllowedTabUrl(url)) return null;

        var now = DateTime.UtcNow;
        if (State.ActiveTabIndex >= 0 && State.ActiveTabIndex < State.Tabs.Count)
            State.Tabs[State.ActiveTabIndex].LastActiveUtc = now;
        var tab = new BrowserTabState { Url = url, Title = title, LastActiveUtc = now };
        State.Tabs.Add(tab);
        State.ActiveTabIndex = State.Tabs.Count - 1;
        Save();
        return tab;
    }

    public bool SelectTab(Guid tabId)
    {
        var index = State.Tabs.FindIndex(tab => tab.Id == tabId);
        if (index < 0) return false;
        var now = DateTime.UtcNow;
        if (State.ActiveTabIndex >= 0 && State.ActiveTabIndex < State.Tabs.Count)
            State.Tabs[State.ActiveTabIndex].LastActiveUtc = now;
        State.ActiveTabIndex = index;
        State.Tabs[index].LastActiveUtc = now;
        Save();
        return true;
    }

    public bool CloseTab(Guid tabId)
    {
        var index = State.Tabs.FindIndex(tab => tab.Id == tabId);
        if (index < 0) return false;

        State.Tabs.RemoveAt(index);
        if (State.Tabs.Count == 0)
            State.Tabs.Add(BrowserTabState.New());

        if (index < State.ActiveTabIndex) State.ActiveTabIndex--;
        else if (index == State.ActiveTabIndex)
        {
            State.ActiveTabIndex = Math.Min(index, State.Tabs.Count - 1);
            State.Tabs[State.ActiveTabIndex].LastActiveUtc = DateTime.UtcNow;
        }

        Save();
        return true;
    }

    public bool SetPinned(Guid tabId, bool isPinned)
    {
        var tab = State.Tabs.FirstOrDefault(item => item.Id == tabId);
        if (tab is null) return false;
        tab.IsPinned = isPinned;
        Save();
        return true;
    }

    public bool SetMemorySaverEnabled(Guid tabId, bool enabled)
    {
        var tab = State.Tabs.FirstOrDefault(item => item.Id == tabId);
        if (tab is null) return false;
        tab.MemorySaverEnabled = enabled;
        Save();
        return true;
    }

    public bool SetSuspended(Guid tabId, bool isSuspended)
    {
        var tab = State.Tabs.FirstOrDefault(item => item.Id == tabId);
        if (tab is null) return false;
        tab.IsSuspended = isSuspended;
        Save();
        return true;
    }

    /// <summary>Update the last known URL/title without treating a background snapshot as user activity.</summary>
    public bool UpdateTabSnapshot(Guid tabId, string url, string title)
    {
        if (!IsAllowedTabUrl(url)) return false;
        var tab = State.Tabs.FirstOrDefault(item => item.Id == tabId);
        if (tab is null) return false;
        tab.Url = url;
        tab.Title = string.IsNullOrWhiteSpace(title) ? url : title[..Math.Min(title.Length, 500)];
        Save();
        return true;
    }

    public bool SetProtected(Guid tabId, bool isProtected)
    {
        var tab = State.Tabs.FirstOrDefault(item => item.Id == tabId);
        if (tab is null) return false;
        tab.IsProtected = isProtected;
        Save();
        return true;
    }

    public bool UpdateTab(Guid tabId, string url, string title)
    {
        if (!IsAllowedTabUrl(url)) return false;
        var tab = State.Tabs.FirstOrDefault(item => item.Id == tabId);
        if (tab is null) return false;

        tab.Url = url;
        tab.Title = string.IsNullOrWhiteSpace(title) ? url : title[..Math.Min(title.Length, 500)];
        tab.LastActiveUtc = DateTime.UtcNow;
        Save();
        return true;
    }

    public void RecordVisit(string url, string title, DateTime? visitedUtc = null)
    {
        if (!IsWebUrl(url)) return;

        State.History.Insert(0, new HistoryEntry
        {
            Url = url,
            Title = string.IsNullOrWhiteSpace(title) ? url : title[..Math.Min(title.Length, 500)],
            VisitedUtc = (visitedUtc ?? DateTime.UtcNow).ToUniversalTime()
        });
        if (State.History.Count > 2000)
            State.History.RemoveRange(2000, State.History.Count - 2000);
        Save();
    }

    public bool AddBookmark(string url, string title, string folder = "")
    {
        if (!IsWebUrl(url) || State.Bookmarks.Any(item =>
            string.Equals(item.Url, url, StringComparison.OrdinalIgnoreCase)))
            return false;

        State.Bookmarks.Add(new BookmarkEntry
        {
            Url = url,
            Title = string.IsNullOrWhiteSpace(title) ? url : title[..Math.Min(title.Length, 500)],
            Folder = string.IsNullOrWhiteSpace(folder) ? "" : folder[..Math.Min(folder.Length, 200)]
        });
        Save();
        return true;
    }

    public bool UpdateBookmark(Guid bookmarkId, string title, string url, string folder = "")
    {
        if (!IsWebUrl(url) || State.Bookmarks.Any(item => item.Id != bookmarkId
            && string.Equals(item.Url, url, StringComparison.OrdinalIgnoreCase)))
            return false;
        var bookmark = State.Bookmarks.FirstOrDefault(item => item.Id == bookmarkId);
        if (bookmark is null) return false;
        bookmark.Title = string.IsNullOrWhiteSpace(title) ? url : title[..Math.Min(title.Length, 500)];
        bookmark.Url = url;
        bookmark.Folder = string.IsNullOrWhiteSpace(folder) ? "" : folder[..Math.Min(folder.Length, 200)];
        Save();
        return true;
    }

    public bool RemoveHistoryEntry(Guid historyId)
    {
        var removed = State.History.RemoveAll(item => item.Id == historyId) > 0;
        if (removed) Save();
        return removed;
    }

    public void ClearHistory()
    {
        if (State.History.Count == 0) return;
        State.History.Clear();
        Save();
    }

    public bool RemoveBookmark(Guid bookmarkId)
    {
        var removed = State.Bookmarks.RemoveAll(item => item.Id == bookmarkId) > 0;
        if (removed) Save();
        return removed;
    }

    public IReadOnlyList<HistoryEntry> SearchHistory(string query, int limit = 100)
    {
        limit = Math.Clamp(limit, 1, 500);
        if (string.IsNullOrWhiteSpace(query))
            return State.History.Take(limit).ToArray();

        return State.History
            .Where(item => item.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                || item.Url.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(limit)
            .ToArray();
    }

    private void Save() => _store.Save(State);

    private static bool IsAllowedTabUrl(string? value) =>
        string.Equals(value, "about:blank", StringComparison.OrdinalIgnoreCase) || IsWebUrl(value);

    private static bool IsWebUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
