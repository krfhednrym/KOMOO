using System.Text.Json;

namespace Komoo.Core.Usage;

public sealed class UsageData
{
    /// <summary>Day (yyyy-MM-dd, local) → site → bytes.</summary>
    public Dictionary<string, Dictionary<string, long>> Days { get; set; } = [];
    /// <summary>Site → bytes since the first record; survives daily pruning.</summary>
    public Dictionary<string, long> Lifetime { get; set; } = [];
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
    private readonly UsageData _data;
    private readonly HashSet<string> _seen = [];
    private readonly Queue<string> _seenOrder = [];

    public long SessionBytes { get; private set; }
    /// <summary>False when the file exists but could not be read: saving would destroy it.</summary>
    public bool CanSave { get; }

    public UsageLedger(string path)
    {
        _path = path;
        _data = new UsageData();
        CanSave = true;
        if (!File.Exists(path)) return;
        try
        {
            var loaded = JsonSerializer.Deserialize<UsageData>(File.ReadAllText(path));
            if (loaded?.Days is not null && loaded.Lifetime is not null) _data = loaded;
        }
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
        if (fromCache || bytes <= 0 || string.IsNullOrWhiteSpace(site) || !_seen.Add(requestId)) return false;
        _seenOrder.Enqueue(requestId);
        if (_seenOrder.Count > RememberedRequests) _seen.Remove(_seenOrder.Dequeue());

        site = site.ToLowerInvariant();
        var key = Key(localTime);
        if (!_data.Days.TryGetValue(key, out var day))
        {
            _data.Days[key] = day = [];
            var oldest = Key(localTime.AddDays(-(KeptDays - 1)));
            foreach (var old in _data.Days.Keys.Where(k => string.CompareOrdinal(k, oldest) < 0).ToArray())
                _data.Days.Remove(old);
        }
        day[site] = day.GetValueOrDefault(site) + bytes;
        _data.Lifetime[site] = _data.Lifetime.GetValueOrDefault(site) + bytes;
        SessionBytes += bytes;
        return true;
    }

    /// <summary>Total for today and the days before it (days = 1 means today only).</summary>
    public long Total(int days, DateTime today) => Sites(days, today).Sum(s => s.Bytes);

    public long LifetimeTotal => _data.Lifetime.Values.Sum();

    /// <summary>Sites by usage, largest first.</summary>
    public IReadOnlyList<(string Site, long Bytes)> Sites(int days, DateTime today)
    {
        var from = Key(today.AddDays(-(Math.Clamp(days, 1, KeptDays) - 1)));
        var to = Key(today);
        return _data.Days
            .Where(d => string.CompareOrdinal(d.Key, from) >= 0 && string.CompareOrdinal(d.Key, to) <= 0)
            .SelectMany(d => d.Value)
            .GroupBy(p => p.Key, p => p.Value)
            .Select(g => (Site: g.Key, Bytes: g.Sum()))
            .OrderByDescending(s => s.Bytes)
            .ToArray();
    }

    public void Clear()
    {
        _data.Days.Clear();
        _data.Lifetime.Clear();
        SessionBytes = 0;
    }

    public bool Save()
    {
        if (!CanSave) return false;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        File.WriteAllText(_path + ".tmp", JsonSerializer.Serialize(_data));
        File.Move(_path + ".tmp", _path, overwrite: true);
        return true;
    }

    private static string Key(DateTime day) => day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
