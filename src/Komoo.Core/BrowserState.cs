using System.Text.Json;

namespace Komoo.Core;

public sealed class BrowserState
{
    public List<BrowserTabState> Tabs { get; set; } = [BrowserTabState.New()];
    public int ActiveTabIndex { get; set; }
    public List<BookmarkEntry> Bookmarks { get; set; } = [];
    public List<HistoryEntry> History { get; set; } = [];
}

public sealed class BrowserTabState
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Url { get; set; } = "about:blank";
    public string Title { get; set; } = "New tab";
    public bool IsPinned { get; set; }
    public bool IsProtected { get; set; }
    /// <summary>Whether this tab participates in the global Memory Saver.</summary>
    public bool MemorySaverEnabled { get; set; } = true;
    public bool IsSuspended { get; set; }
    public DateTime LastActiveUtc { get; set; } = DateTime.UtcNow;

    public static BrowserTabState New() => new();
}

public sealed class BookmarkEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public string Folder { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class HistoryEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime VisitedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class BrowserStateStore(string path)
{
    private const int MaxTabs = 30;
    private const int MaxBookmarks = 5000;
    private const int MaxHistory = 2000;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public BrowserState Load()
    {
        // File.Exists can hide access errors by returning false. Inspect attributes so
        // transient IO/permission failures are not mistaken for a missing state file.
        try
        {
            _ = File.GetAttributes(path);
        }
        catch (FileNotFoundException)
        {
            return new BrowserState();
        }
        catch (DirectoryNotFoundException)
        {
            return new BrowserState();
        }

        try
        {
            var state = JsonSerializer.Deserialize<BrowserState>(File.ReadAllText(path));
            if (state is null || state.Tabs is null || state.Bookmarks is null || state.History is null)
                throw new JsonException("Browser state does not match the expected schema.");
            return Normalize(state);
        }
        catch (JsonException)
        {
            // Only malformed JSON is recoverable as an empty state. IO and permission
            // failures deliberately propagate so a later Save cannot overwrite good data.
            var backup = path + "." + DateTime.UtcNow.Ticks + ".broken";
            try { File.Copy(path, backup); }
            catch (Exception backupError) when (backupError is IOException or UnauthorizedAccessException)
            {
                throw new IOException("Browser state is corrupt and could not be backed up; refusing to replace it.", backupError);
            }
            return new BrowserState();
        }
    }

    public void Save(BrowserState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var safe = Normalize(state);
        var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(directory);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(safe, JsonOptions));
        File.Move(temp, path, overwrite: true);
    }

    private static BrowserState Normalize(BrowserState state)
    {
        state.Tabs ??= [];
        state.Bookmarks ??= [];
        state.History ??= [];

        state.Tabs = state.Tabs
            .Where(tab => tab is not null && IsAllowedUrl(tab.Url))
            .Take(MaxTabs)
            .ToList();

        if (state.Tabs.Count == 0) state.Tabs.Add(BrowserTabState.New());
        state.ActiveTabIndex = Math.Clamp(state.ActiveTabIndex, 0, state.Tabs.Count - 1);

        state.Bookmarks = state.Bookmarks
            .Where(item => item is not null && IsWebUrl(item.Url))
            .Take(MaxBookmarks)
            .ToList();

        state.History = state.History
            .Where(item => item is not null && IsWebUrl(item.Url))
            .OrderByDescending(item => item.VisitedUtc)
            .Take(MaxHistory)
            .ToList();

        var tabIds = new HashSet<Guid>();
        foreach (var tab in state.Tabs)
        {
            if (tab.Id == Guid.Empty || !tabIds.Add(tab.Id))
            {
                do { tab.Id = Guid.NewGuid(); } while (!tabIds.Add(tab.Id));
            }
            tab.Title = Limit(tab.Title, 500, "New tab");
        }
        var bookmarkIds = new HashSet<Guid>();
        foreach (var item in state.Bookmarks)
        {
            if (item.Id == Guid.Empty || !bookmarkIds.Add(item.Id))
            {
                do { item.Id = Guid.NewGuid(); } while (!bookmarkIds.Add(item.Id));
            }
            item.Title = Limit(item.Title, 500, item.Url);
            item.Folder = Limit(item.Folder, 200, "");
        }
        var historyIds = new HashSet<Guid>();
        foreach (var item in state.History)
        {
            if (item.Id == Guid.Empty || !historyIds.Add(item.Id))
            {
                do { item.Id = Guid.NewGuid(); } while (!historyIds.Add(item.Id));
            }
            item.Title = Limit(item.Title, 500, item.Url);
        }
        return state;
    }

    private static string Limit(string? value, int max, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value[..Math.Min(value.Length, max)];

    private static bool IsAllowedUrl(string? value) =>
        string.Equals(value, "about:blank", StringComparison.OrdinalIgnoreCase) || IsWebUrl(value);

    private static bool IsWebUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
