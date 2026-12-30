using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Komoo.Core.Downloads;

[JsonConverter(typeof(JsonStringEnumConverter<DownloadState>))]
public enum DownloadState { Queued, Running, Paused, Completed, Failed }

public sealed class DownloadItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Needed to resume. It can carry a token, so it must never be written to a log.</summary>
    public string Url { get; set; } = "";
    public string Folder { get; set; } = "";
    public string FileName { get; set; } = "";
    public int Connections { get; set; } = 8;
    public DownloadState State { get; set; }
    public DownloadOutcome? Outcome { get; set; }
    [JsonIgnore] public DownloadProgress? Progress { get; set; }
}

/// <summary>
/// The list of downloads, kept across restarts. Call every member from one thread (the UI thread);
/// <see cref="Changed"/> and progress are raised on that thread's synchronization context.
/// </summary>
public sealed class DownloadQueue
{
    private readonly string _path;
    private readonly Func<DownloadRequest, IProgress<DownloadProgress>, CancellationToken, Task<DownloadOutcome>> _run;
    private readonly List<DownloadItem> _items = [];
    private readonly Dictionary<Guid, (CancellationTokenSource Stop, Task Task)> _running = [];
    private readonly int _parallel;
    private bool _closing;

    public IReadOnlyList<DownloadItem> Items => _items;
    public event Action? Changed;
    /// <summary>False when the list exists but could not be read: saving would destroy it.</summary>
    public bool CanSave { get; private set; } = true;
    /// <summary>Last persistence warning/error. Cleared after a successful save.</summary>
    public string? PersistenceError { get; private set; }
    private readonly int _ownerThreadId = Environment.CurrentManagedThreadId;
    private readonly SynchronizationContext? _ownerContext = SynchronizationContext.Current;

    public DownloadQueue(string path,
        Func<DownloadRequest, IProgress<DownloadProgress>, CancellationToken, Task<DownloadOutcome>> run,
        int parallel = 2)
    {
        _path = path;
        _run = run;
        _parallel = Math.Clamp(parallel, 1, 8);
        try
        {
            var loaded = JsonSerializer.Deserialize<List<DownloadItem>>(File.ReadAllText(path));
            if (loaded is null || loaded.Any(i => i is null || i.Url is null || i.Folder is null || i.FileName is null))
                throw new JsonException("Unexpected download list shape.");
            // Persisted queue files are user data and may contain duplicate or empty IDs
            // (for example after manual edits or damaged restores). A duplicate ID would
            // overwrite the running-task dictionary entry and could let aria2 outlive CloseAsync.
            var ids = new HashSet<Guid>();
            foreach (var item in loaded)
            {
                while (item.Id == Guid.Empty || !ids.Add(item.Id))
                    item.Id = Guid.NewGuid();
                // Nothing is running after a restart; the user decides when to continue.
                if (item.State is DownloadState.Running or DownloadState.Queued)
                    item.State = DownloadState.Paused;
            }
            _items.AddRange(loaded);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { }
        catch (JsonException)
        {
            var backup = path + "." + DateTime.UtcNow.Ticks + ".broken";
            try
            {
                File.Copy(path, backup);
                PersistenceError = $"The saved download list was invalid and was backed up to '{backup}'.";
            }
            catch (Exception backupError) when (backupError is IOException or UnauthorizedAccessException)
            {
                CanSave = false;
                PersistenceError = $"The saved download list could not be read or backed up: {backupError.Message}";
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            CanSave = false;
            PersistenceError = $"The saved download list could not be read; saving is disabled to protect it: {e.Message}";
        }
    }

    public DownloadItem Add(Uri url, string folder, string fileName, int connections = 8)
    {
        AssertOwnerThread();
        // Rejects unsupported addresses and unsafe names before they are stored.
        Aria2Downloader.Arguments(new(url, folder, fileName, connections));
        var item = new DownloadItem
        {
            Url = url.AbsoluteUri, Folder = folder, FileName = fileName, Connections = connections,
            State = DownloadState.Queued,
        };
        _items.Add(item);
        Update();
        return item;
    }

    public void Resume(Guid id)
    {
        AssertOwnerThread();
        if (Find(id) is not { State: DownloadState.Paused or DownloadState.Failed } item) return;
        item.State = DownloadState.Queued;
        item.Outcome = null;
        Update();
    }

    public void Pause(Guid id)
    {
        AssertOwnerThread();
        if (Find(id) is not { } item) return;
        if (_running.TryGetValue(id, out var run)) run.Stop.Cancel();
        else if (item.State == DownloadState.Queued) { item.State = DownloadState.Paused; Update(); }
    }

    /// <summary>Removes the entry only. Downloaded and partial files stay on disk.</summary>
    public bool Remove(Guid id)
    {
        AssertOwnerThread();
        if (_running.ContainsKey(id) || Find(id) is not { } item) return false;
        _items.Remove(item);
        Update();
        return true;
    }

    /// <summary>Pauses everything and waits, so no download process outlives the program.</summary>
    public async Task CloseAsync()
    {
        AssertOwnerThread();
        _closing = true;
        var tasks = _running.Values.Select(r => r.Task).ToArray();
        foreach (var run in _running.Values.ToArray()) run.Stop.Cancel();
        await Task.WhenAll(tasks);
        foreach (var item in _items.Where(i => i.State == DownloadState.Queued)) item.State = DownloadState.Paused;
        Save();
        Changed?.Invoke();
    }

    [Conditional("DEBUG")]
    private void AssertOwnerThread()
    {
        if (_ownerContext is null) return; // Headless tests/hosts have no UI context to enforce.
        Debug.Assert(Environment.CurrentManagedThreadId == _ownerThreadId,
            "DownloadQueue public members must be called from the owning UI thread.");
    }

    private DownloadItem? Find(Guid id) => _items.FirstOrDefault(i => i.Id == id);

    private void Update()
    {
        while (!_closing && _running.Count < _parallel
            && _items.FirstOrDefault(i => i.State == DownloadState.Queued) is { } next)
        {
            next.State = DownloadState.Running;
            var stop = new CancellationTokenSource();
            var started = new TaskCompletionSource();
            _running[next.Id] = (stop, RunAsync(next, stop, started.Task));
            started.SetResult();
        }
        Save();
        Changed?.Invoke();
    }

    private async Task RunAsync(DownloadItem item, CancellationTokenSource stop, Task registered)
    {
        var outcome = DownloadOutcome.Failed;
        try
        {
            await registered; // never finish before the entry is in _running
            var progress = new Progress<DownloadProgress>(p => { item.Progress = p; Changed?.Invoke(); });
            outcome = await _run(new(new Uri(item.Url), item.Folder, item.FileName, item.Connections),
                progress, stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            outcome = DownloadOutcome.Paused;
        }
        catch (Exception)
        {
            // A delegate may throw instead of returning a DownloadOutcome. Never leave
            // a faulted task in _running or let CloseAsync fail because of one item.
            outcome = DownloadOutcome.Failed;
        }
        finally
        {
            item.Outcome = outcome;
            item.State = outcome switch
            {
                DownloadOutcome.Completed => DownloadState.Completed,
                DownloadOutcome.Paused => DownloadState.Paused,
                _ => DownloadState.Failed,
            };
            item.Progress = null;
            _running.Remove(item.Id);
            stop.Dispose();
            Update();
        }
    }

    private bool Save()
    {
        if (!CanSave) return false;
        var temp = _path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.WriteAllText(temp, JsonSerializer.Serialize(_items));
            File.Move(temp, _path, overwrite: true);
            PersistenceError = null;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            PersistenceError = $"Could not save the download list; the previous saved file was left untouched: {e.Message}";
            try
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
            catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }
}
