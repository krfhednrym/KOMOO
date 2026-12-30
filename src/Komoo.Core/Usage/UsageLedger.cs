using System.Text.Json;

namespace Komoo.Core.Usage;

public sealed class UsageData
{
    /// <summary>Day (yyyy-MM-dd, local) → site → bytes.</summary>
    public Dictionary<string, Dictionary<string, long>>? Days { get; set; }
    /// <summary>Site → bytes since the first record; survives daily pruning.</summary>
    public Dictionary<string, long>? Lifetime { get; set; }
}

/// <summary>
/// Counts bytes actually received by KOMOO, per site and day. Not OS-wide usage.
/// Not thread-safe: call from one thread (the UI thread).
/// </summary>
public sealed class UsageLedger
{
    public const int KeptDays = 400;
    private const int RememberedRequests = 4000;

    private readonly string _path;
    private Dictionary<string, Dictionary<string, long>> _days = [];
    private Dictionary<string, long> _lifetime = [];
    private readonly HashSet<string> _seen = [];
    private readonly Queue<string> _seenOrder = [];

    public long SessionBytes { get; private set; }
    /// <summary>False when the file exists but could not be read: saving would destroy it.</summary>
    public bool CanSave { get; }

    public UsageLedger(string path)
    {
        _path = path;
        CanSave = true;
        try
        {
            // Read directly: File.Exists also returns false for access errors, which must not
            // be mistaken for "no file yet".
            var loaded = JsonSerializer.Deserialize<UsageData>(File.ReadAllText(path));
            // Valid JSON of the wrong shape is damage too: back it up instead of overwriting it.
            if (loaded?.Days is null || loaded.Lifetime is null || loaded.Days.Values.Any(day => day is null))
                throw new JsonException("Unexpected usage data shape.");
            _days = loaded.Days;
            _lifetime = loaded.Lifetime;
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { }
        catch (JsonException)
        {
            try { File.Copy(path, path + "." + DateTime.UtcNow.Ticks + ".broken"); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { CanSave = false; }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { CanSave = false; }
    }

    /// <summary>
    /// Records one finished request. Cached responses cost no network data, and the same
    /// request id seen twice (two instrumentation paths) is counted once.
    /// </summary>
    public bool Record(string requestId, string site, long bytes, bool fromCache, DateTime localTime)
    {
        if (fromCache || bytes <= 0 || string.IsNullOrWhiteSpace(requestId) || string.IsNullOrWhiteSpace(site)
            || !_seen.Add(requestId)) return false;
        _seenOrder.Enqueue(requestId);
        if (_seenOrder.Count > RememberedRequests) _seen.Remove(_seenOrder.Dequeue());

        site = site.ToLowerInvariant();
        var key = Key(localTime);
        if (!_days.TryGetValue(key, out var day))
        {
            _days[key] = day = [];
            var oldest = Key(localTime.AddDays(-(KeptDays - 1)));
            foreach (var old in _days.Keys.Where(k => string.CompareOrdinal(k, oldest) < 0).ToArray())
                _days.Remove(old);
        }
        day[site] = day.GetValueOrDefault(site) + bytes;
        _lifetime[site] = _lifetime.GetValueOrDefault(site) + bytes;
        SessionBytes += bytes;
        return true;
    }

    /// <summary>Total for today and the days before it (days = 1 means today only).</summary>
    public long Total(int days, DateTime today) => Sites(days, today).Sum(s => s.Bytes);

    public long LifetimeTotal => _lifetime.Values.Sum();

    /// <summary>Sites by usage, largest first.</summary>
    public IReadOnlyList<(string Site, long Bytes)> Sites(int days, DateTime today)
    {
        var from = Key(today.AddDays(-(Math.Clamp(days, 1, KeptDays) - 1)));
        var to = Key(today);
        return _days
            .Where(d => string.CompareOrdinal(d.Key, from) >= 0 && string.CompareOrdinal(d.Key, to) <= 0)
            .SelectMany(d => d.Value)
            .GroupBy(p => p.Key, p => p.Value)
            .Select(g => (Site: g.Key, Bytes: g.Sum()))
            .OrderByDescending(s => s.Bytes)
            .ToArray();
    }

    public void Clear()
    {
        _days.Clear();
        _lifetime.Clear();
        _seen.Clear();
        _seenOrder.Clear();
        SessionBytes = 0;
    }

    /// <summary>Returns false (and leaves the old file as it was) if the data cannot be written.</summary>
    public bool Save()
    {
        if (!CanSave) return false;
        var temp = _path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.WriteAllText(temp, JsonSerializer.Serialize(new UsageData { Days = _days, Lifetime = _lifetime }));
            File.Move(temp, _path, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }

    private static string Key(DateTime day) => day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
