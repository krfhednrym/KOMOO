// Real downloads with aria2c against a local server. Usage: [path to aria2c]
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Komoo.Core.Downloads;

var failed = 0;
void Check(bool ok, string name) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) failed++; }

var payload = new byte[12 * 1024 * 1024];
new Random(7).NextBytes(payload);
var ranges = new ConcurrentBag<long>();
var delay = 0;

var socket = new TcpListener(IPAddress.Loopback, 0);
socket.Start();
var port = ((IPEndPoint)socket.LocalEndpoint).Port;
socket.Stop();
var server = new HttpListener();
var baseUrl = $"http://127.0.0.1:{port}/";
server.Prefixes.Add(baseUrl);
server.Start();
_ = Task.Run(async () =>
{
    while (server.IsListening)
    {
        var context = await server.GetContextAsync();
        _ = Task.Run(async () =>
        {
            try
            {
                var response = context.Response;
                if (context.Request.Url!.AbsolutePath != "/file.bin") { response.StatusCode = 404; response.Close(); return; }
                long from = 0, to = payload.Length - 1;
                if (context.Request.Headers["Range"] is { } header)
                {
                    var parts = header["bytes=".Length..].Split('-');
                    from = long.Parse(parts[0]);
                    if (parts[1].Length > 0) to = long.Parse(parts[1]);
                    response.StatusCode = 206;
                    response.AddHeader("Content-Range", $"bytes {from}-{to}/{payload.Length}");
                    ranges.Add(from);
                }
                response.AddHeader("Accept-Ranges", "bytes");
                response.ContentLength64 = to - from + 1;
                for (var at = from; at <= to; at += 64 * 1024)
                {
                    await response.OutputStream.WriteAsync(payload.AsMemory((int)at, (int)Math.Min(64 * 1024, to - at + 1)));
                    if (delay > 0) await Task.Delay(delay);
                }
                response.Close();
            }
            catch (Exception) { /* client went away (pause) */ }
        });
    }
});

var downloader = new Aria2Downloader(args.Length > 0 ? args[0] : "aria2c");
var folder = Directory.CreateTempSubdirectory("komoo-dl").FullName;
var url = new Uri(baseUrl + "file.bin");
string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
var expected = Convert.ToHexString(SHA256.HashData(payload));

var outcome = await downloader.RunAsync(new(url, folder, "a.bin", 4));
Check(outcome == DownloadOutcome.Completed && Hash(Path.Combine(folder, "a.bin")) == expected, "segmented download matches");
Check(ranges.Where(r => r > 0).Distinct().Count() >= 2, "several parts were requested");

delay = 60;
var request = new DownloadRequest(url, folder, "b.bin", 4);
using (var pause = new CancellationTokenSource(TimeSpan.FromSeconds(1.8)))
    outcome = await downloader.RunAsync(request, null, pause.Token);
var partial = Path.Combine(folder, "b.bin");
Check(outcome == DownloadOutcome.Paused && File.Exists(partial + ".aria2"), "pause keeps resume information");

var other = await downloader.RunAsync(request with { Url = new Uri(baseUrl + "file.bin?other") });
Check(other == DownloadOutcome.DifferentSource, "partial file is not resumed from another address");

// Kill it a few more times at different moments: the saved state must stay usable.
foreach (var seconds in new[] { 0.15, 0.4, 0.9 })
    using (var pause = new CancellationTokenSource(TimeSpan.FromSeconds(seconds)))
        await downloader.RunAsync(request, null, pause.Token);

using (var pause = new CancellationTokenSource(TimeSpan.FromSeconds(1.5)))
{
    var one = downloader.RunAsync(new(url, folder, "d.bin", 2), null, pause.Token);
    var two = await downloader.RunAsync(new(url, folder, "D.BIN", 2));
    Check(two == DownloadOutcome.Busy, "same file cannot be downloaded twice at once");
    await one;
}

delay = 0;
ranges.Clear();
outcome = await downloader.RunAsync(request);
Check(outcome == DownloadOutcome.Completed && Hash(partial) == expected, "resume after restart matches");
Check(ranges.Any(r => r > 0), "resume requested at least one later range");

File.WriteAllText(Path.Combine(folder, "mine.txt"), "user data");
outcome = await downloader.RunAsync(new(url, folder, "mine.txt"));
Check(outcome == DownloadOutcome.FileExists && File.ReadAllText(Path.Combine(folder, "mine.txt")) == "user data", "existing file is never touched");
Check(await downloader.RunAsync(new(new Uri(baseUrl + "none"), folder, "c.bin")) == DownloadOutcome.NotFound, "missing file reported");

bool Refused(DownloadRequest r) { try { Aria2Downloader.Arguments(r); return false; } catch (ArgumentException) { return true; } }
Check(Refused(new(url, folder, "../x")) && Refused(new(url, folder, "..")) && Refused(new(new Uri("file:///etc/passwd"), folder, "p")), "unsafe names and schemes refused");
Check(new[] { "CON", "CON.txt", "NUL", "AUX.log", "PRN", "COM1", "LPT9", "COM¹", "CONIN$", "CONOUT$", "CON .txt", "bad.", "bad ", "bad\u0001name", new string('x', 256) }
    .All(name => Refused(new(url, folder, name))), "reserved devices, control characters, trailing dots/spaces and overlong Windows names are refused");
Check(Refused(new(url, " ", "safe.bin")), "blank download folder is refused");
Check(Aria2Downloader.ParseProgress("[#1a2b3c 4.0MiB/12MiB(33%) CN:4 DL:2.1MiB ETA:3s]") is { Percent: 33, Connections: 4, Speed: "2.1MiB" }, "progress line parsed");

Check(!File.Exists(partial + ".komoo") && !File.Exists(partial + ".aria2"), "no leftover files after completion");
Check(await new Aria2Downloader(Path.Combine(folder, "no-aria2")).RunAsync(new(url, folder, "e.bin")) == DownloadOutcome.EngineMissing
    && !File.Exists(Path.Combine(folder, "e.bin.komoo")), "missing engine reported without leftovers");

// Queue: the list survives a restart and a real download continues from where it stopped.
var list = Path.Combine(folder, "list", "downloads.json");
async Task Until(Func<bool> done) { for (var i = 0; i < 600 && !done(); i++) await Task.Delay(50); }
delay = 60;
var queue = new DownloadQueue(list, downloader.RunAsync, parallel: 1);
var first = queue.Add(url, folder, "q1.bin", 4);
var second = queue.Add(url, folder, "q2.bin", 4);
Check(first.State == DownloadState.Running && second.State == DownloadState.Queued, "only the allowed number run at once");
Check(!queue.Remove(first.Id), "a running download cannot be removed");
await Task.Delay(1200);
await queue.CloseAsync();
Check(first.State == DownloadState.Paused && second.State == DownloadState.Paused, "closing pauses everything");

delay = 0;
var reopened = new DownloadQueue(list, downloader.RunAsync, parallel: 1);
Check(reopened.Items.Count == 2 && reopened.Items.All(i => i.State == DownloadState.Paused), "list is back after restart, nothing starts alone");
foreach (var item in reopened.Items.ToArray()) reopened.Resume(item.Id);
await Until(() => reopened.Items.All(i => i.State == DownloadState.Completed));
Check(reopened.Items.All(i => i.State == DownloadState.Completed)
    && Hash(Path.Combine(folder, "q1.bin")) == expected && Hash(Path.Combine(folder, "q2.bin")) == expected, "both finish and match");
Check(reopened.Remove(reopened.Items[0].Id) && File.Exists(Path.Combine(folder, "q1.bin")), "removing an entry keeps the file");

// A malformed/restored queue can contain duplicate or empty item IDs. Repair them
// before any item can be resumed, otherwise the running-task dictionary can lose a process.
var duplicateQueuePath = Path.Combine(folder, "duplicate-ids.json");
var duplicateId = Guid.NewGuid();
var duplicateQueueData = new[]
{
    new DownloadItem { Id = duplicateId, Url = url.AbsoluteUri, Folder = folder, FileName = "duplicate-one.bin", State = DownloadState.Running },
    new DownloadItem { Id = duplicateId, Url = url.AbsoluteUri, Folder = folder, FileName = "duplicate-two.bin", State = DownloadState.Queued },
    new DownloadItem { Id = Guid.Empty, Url = url.AbsoluteUri, Folder = folder, FileName = "empty-id.bin", State = DownloadState.Queued }
};
File.WriteAllText(duplicateQueuePath, System.Text.Json.JsonSerializer.Serialize(duplicateQueueData));
var repairedQueue = new DownloadQueue(duplicateQueuePath, downloader.RunAsync);
Check(repairedQueue.Items.Count == 3
    && repairedQueue.Items.All(item => item.Id != Guid.Empty)
    && repairedQueue.Items.Select(item => item.Id).Distinct().Count() == 3
    && repairedQueue.Items.All(item => item.State == DownloadState.Paused),
    "duplicate and empty persisted download IDs are repaired before resume");
await repairedQueue.CloseAsync();
var persistedRepairedQueue = new DownloadQueue(duplicateQueuePath, downloader.RunAsync);
Check(persistedRepairedQueue.Items.Count == 3
    && persistedRepairedQueue.Items.All(item => item.Id != Guid.Empty)
    && persistedRepairedQueue.Items.Select(item => item.Id).Distinct().Count() == 3
    && persistedRepairedQueue.Items.All(item => item.State == DownloadState.Paused),
    "repaired download IDs are persisted and remain unique after a second restart");
await persistedRepairedQueue.CloseAsync();

// A delegate that throws OperationCanceledException after Pause must become Paused,
// and CloseAsync must not fault or leave a running entry behind.
var cancelStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
var cancelQueue = new DownloadQueue(Path.Combine(folder, "cancel-list.json"),
    async (_, _, token) =>
    {
        cancelStarted.TrySetResult(true);
        await Task.Delay(Timeout.Infinite, token);
        return DownloadOutcome.Completed;
    }, parallel: 1);
var cancelItem = cancelQueue.Add(url, folder, "queue-cancel.bin");
await cancelStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
cancelQueue.Pause(cancelItem.Id);
await Until(() => cancelItem.State == DownloadState.Paused);
Check(cancelItem.State == DownloadState.Paused && cancelItem.Outcome == DownloadOutcome.Paused,
    "queue normalizes cancellation exceptions to Paused");
await cancelQueue.CloseAsync();
Check(true, "CloseAsync completes after a cancellation exception");

// An unsolicited cancellation is a failed item, not a faulted background task.
var unexpectedCancelQueue = new DownloadQueue(Path.Combine(folder, "unexpected-cancel.json"),
    (_, _, _) => Task.FromException<DownloadOutcome>(new OperationCanceledException("unexpected cancellation")));
var unexpectedCancel = unexpectedCancelQueue.Add(url, folder, "unexpected-cancel.bin");
await Until(() => unexpectedCancel.State == DownloadState.Failed);
Check(unexpectedCancel.State == DownloadState.Failed, "unsolicited OperationCanceledException becomes Failed");
await unexpectedCancelQueue.CloseAsync();

var closeStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
var closeQueue = new DownloadQueue(Path.Combine(folder, "close-cancel.json"),
    async (_, _, token) =>
    {
        closeStarted.TrySetResult(true);
        await Task.Delay(Timeout.Infinite, token);
        return DownloadOutcome.Completed;
    }, parallel: 1);
var closeItem = closeQueue.Add(url, folder, "close-cancel.bin");
await closeStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
await closeQueue.CloseAsync();
Check(closeItem.State == DownloadState.Paused, "CloseAsync cancels and waits for an OperationCanceledException safely");

// Simulate a failed temp write without changing the last good queue file.
var saveDir = Path.Combine(folder, "save-failure");
Directory.CreateDirectory(saveDir);
var savePath = Path.Combine(saveDir, "downloads.json");
File.WriteAllText(savePath, "[]");
Directory.CreateDirectory(savePath + ".tmp");
var originalSavedList = File.ReadAllText(savePath);
Func<DownloadRequest, IProgress<DownloadProgress>, CancellationToken, Task<DownloadOutcome>> noOpRun =
    (request, progress, token) => Task.FromResult(DownloadOutcome.Paused);
var persistenceQueue = new DownloadQueue(savePath, noOpRun, parallel: 1);
var failedSaveItem = persistenceQueue.Add(url, folder, "persist-fail.bin");
await Until(() => failedSaveItem.State == DownloadState.Paused);
Check(persistenceQueue.CanSave && !string.IsNullOrWhiteSpace(persistenceQueue.PersistenceError),
    "queue exposes persistence failure");
Check(File.ReadAllText(savePath) == originalSavedList,
    "failed temp write leaves the last good queue file untouched");
Directory.Delete(savePath + ".tmp", recursive: true);
var retrySaveItem = persistenceQueue.Add(url, folder, "persist-retry.bin");
await Until(() => retrySaveItem.State == DownloadState.Paused);
Check(persistenceQueue.PersistenceError is null
    && File.ReadAllText(savePath).Contains("persist-retry.bin", StringComparison.Ordinal),
    "queue clears persistence error after a successful retry");
await persistenceQueue.CloseAsync();

File.WriteAllText(list, "[null]");
var damaged = new DownloadQueue(list, downloader.RunAsync);
Check(damaged.Items.Count == 0 && damaged.CanSave && Directory.GetFiles(Path.GetDirectoryName(list)!, "*.broken").Length == 1, "damaged list is backed up");
var refused = false;
try { damaged.Add(url, folder, "../x"); } catch (ArgumentException) { refused = true; }
Check(refused && damaged.Items.Count == 0, "unsafe name never enters the list");

server.Stop();
Directory.Delete(folder, true);
Console.WriteLine(failed == 0 ? "ALL PASSED" : $"{failed} FAILED");
return failed;
