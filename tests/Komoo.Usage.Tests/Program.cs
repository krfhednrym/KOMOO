using Komoo.Core.Usage;

var failed = 0;
void Check(bool ok, string name) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) failed++; }
var root = Directory.CreateTempSubdirectory("komoo-usage").FullName;
var file = Path.Combine(root, "usage.json");
var day = new DateTime(2026, 12, 30, 12, 0, 0);

var l = new UsageLedger(file);
Check(l.Record("1", "Kick.com", 100, false, day), "request is counted");
Check(!l.Record("1", "kick.com", 100, false, day), "same request is not counted twice");
Check(!l.Record("2", "kick.com", 100, true, day), "cached response is not counted");
l.Record("3", "youtube.com", 500, false, day.AddDays(-6));
l.Record("4", "kick.com", 7, false, day.AddDays(-7));
Check(l.Total(1, day) == 100 && l.Total(7, day) == 600 && l.Total(30, day) == 607, "today, 7 and 30 days");
Check(l.Sites(30, day)[0] == ("youtube.com", 500L) && l.Sites(30, day)[1] == ("kick.com", 107L), "sites sorted, names merged");
Check(l.Save(), "saves");
var again = new UsageLedger(file);
Check(again.LifetimeTotal == 607 && again.SessionBytes == 0, "lifetime persists, session restarts");
again.Record("5", "kick.com", 1, false, day.AddDays(500));
Check(again.Total(400, day) == 0 && again.LifetimeTotal == 608, "old days pruned, lifetime kept");

File.WriteAllText(file, "{broken");
var broken = new UsageLedger(file);
Check(broken.CanSave && Directory.GetFiles(root, "*.broken").Length == 1, "corrupt file is backed up");

File.WriteAllText(file, "{\"Days\":{},\"Lifetime\":{\"a\":5}}");
using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
{
    var locked = new UsageLedger(file);
    Check(!locked.CanSave && !locked.Save(), "locked file is never overwritten");
}
Check(new UsageLedger(file).LifetimeTotal == 5, "locked file is intact");

foreach (var (json, what) in new[] { ("null", "null"), ("{}", "empty object"), ("{\"Days\":null,\"Lifetime\":{}}", "null days"),
    ("{\"Days\":{},\"Lifetime\":null}", "null lifetime"), ("{\"Days\":{\"2026-12-30\":null},\"Lifetime\":{}}", "null day") })
{
    var dir = Directory.CreateDirectory(Path.Combine(root, "shape-" + what)).FullName;
    var path = Path.Combine(dir, "usage.json");
    File.WriteAllText(path, json);
    var shaped = new UsageLedger(path);
    Check(shaped.CanSave && shaped.Total(30, day) == 0 && Directory.GetFiles(dir, "*.broken").Length == 1,
        $"wrong shape ({what}) is backed up before anything replaces it");
}

var fresh = new UsageLedger(Path.Combine(root, "none", "usage.json"));
Check(fresh.CanSave && !fresh.Record("", "kick.com", 5, false, day), "missing file is fine; empty request id refused");
fresh.Record("9", "kick.com", 5, false, day);
fresh.Clear();
Check(fresh.Record("9", "kick.com", 5, false, day) && fresh.SessionBytes == 5, "clear also forgets seen requests");

Directory.CreateDirectory(Path.Combine(root, "blocked.json"));
var blocked = new UsageLedger(Path.Combine(root, "blocked.json"));
Check(!blocked.Save() && !File.Exists(Path.Combine(root, "blocked.json.tmp")), "unwritable target fails safely");

// WebView2 request correlation: IDs are namespaced by tab and only the normalized host is retained.
var trackedLedger = new UsageLedger(Path.Combine(root, "tracked", "usage.json"));
var tracker = new NetworkUsageTracker(trackedLedger);
var tabA = Guid.NewGuid();
var tabB = Guid.NewGuid();
tracker.RequestStarted(tabA, "same-id", "https://xn--bcher-kva.example/file?token=secret");
tracker.ResponseReceived(tabA, "same-id", "https://xn--bcher-kva.example/file?token=secret", false, false);
Check(tracker.LoadingFinished(tabA, "same-id", 4096, day), "completed network request is counted");
Check(trackedLedger.Total(1, day) == 4096
    && trackedLedger.Sites(1, day).Single().Site == "xn--bcher-kva.example",
    "tracker retains only normalized host and transferred bytes");
tracker.RequestStarted(tabA, "same-id", "https://kick.com/again");
tracker.LoadingFinished(tabA, "same-id", 10, day);
Check(trackedLedger.Total(1, day) == 4096, "repeated CDP request id is deduplicated");
tracker.RequestStarted(tabA, "cache", "https://kick.com/cached");
tracker.RequestServedFromCache(tabA, "cache");
Check(!tracker.LoadingFinished(tabA, "cache", 500, day), "explicit cache event adds no network bytes");
tracker.RequestStarted(tabA, "service-worker", "https://kick.com/sw");
tracker.ResponseReceived(tabA, "service-worker", "https://kick.com/sw", false, true);
Check(!tracker.LoadingFinished(tabA, "service-worker", 700, day), "service-worker response adds no network bytes");
tracker.RequestStarted(tabA, "failed", "https://kick.com/fail");
tracker.LoadingFailed(tabA, "failed");
Check(!tracker.LoadingFinished(tabA, "failed", 100, day), "failed request is not counted");
tracker.RequestStarted(tabA, "unsupported", "data:text/plain,local");
Check(tracker.PendingCount == 0, "non-http schemes are ignored");
tracker.RequestStarted(tabA, "redirect", "http://short.example/start");
tracker.ResponseReceived(tabA, "redirect", "https://final.example/resource", false, false);
Check(tracker.LoadingFinished(tabA, "redirect", 300, day)
    && trackedLedger.Sites(1, day).Any(site => site.Site == "final.example" && site.Bytes == 300),
    "redirect is attributed to the final response host");
tracker.RequestStarted(tabA, "pending-a", "https://kick.com/a");
tracker.RequestStarted(tabB, "pending-b", "https://youtube.com/b");
tracker.ClearTab(tabA);
Check(tracker.PendingCount == 1 && !tracker.LoadingFinished(tabA, "pending-a", 100, day)
    && tracker.LoadingFinished(tabB, "pending-b", 200, day),
    "closing a tab clears only that tab's outstanding requests");

tracker.RequestStarted(tabA, "pending-clear", "https://kick.com/pending");
tracker.ClearAll();
Check(tracker.PendingCount == 0 && !tracker.LoadingFinished(tabA, "pending-clear", 500, day),
    "clearing usage history discards all in-flight requests");

var q = HlsEstimator.ParseMaster("""
#EXTM3U
#EXT-X-STREAM-INF:BANDWIDTH=9000000,AVERAGE-BANDWIDTH=8000000,RESOLUTION=1920x1080,CODECS="avc1.64002a,mp4a.40.2"
1080.m3u8
#EXT-X-STREAM-INF:BANDWIDTH=1000000,RESOLUTION=640x360
360.m3u8
#EXT-X-STREAM-INF:BANDWIDTH=160000
audio.m3u8
""");
Check(q.Count == 2 && q[0].Height == 1080 && q[0].Bandwidth == 8000000 && q[1].Height == 360, "qualities parsed, average preferred");
Check(q[0].EstimateBytes(TimeSpan.FromHours(1)) == 3_600_000_000, "hourly estimate");
Check(HlsEstimator.ParseMaster("#EXTM3U\n#EXTINF:2,\na.ts").Count == 0, "media playlist has no qualities");

Directory.Delete(root, true);
Console.WriteLine(failed == 0 ? "ALL PASSED" : $"{failed} FAILED");
return failed;
