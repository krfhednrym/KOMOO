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

var networkLedger = new UsageLedger(Path.Combine(root, "network", "usage.json"));
var tracker = new NetworkUsageTracker(networkLedger);
var tabA = Guid.NewGuid();
var tabB = Guid.NewGuid();
Check(tracker.RequestStarted(tabA, "same-id", "https://kick.com/watch?token=must-not-be-saved"),
    "network tracker accepts HTTP(S) request");
tracker.ResponseReceived(tabA, "same-id", "https://cdn.kick.com/video/segment.ts", false, false);
Check(tracker.RequestStarted(tabB, "same-id", "https://youtube.com/watch?v=private"),
    "same CDP request id can exist in another tab");
tracker.ResponseReceived(tabB, "same-id", "https://youtube.com/watch?v=private", false, false);
Check(tracker.LoadingFinished(tabA, "same-id", 123, day)
    && tracker.LoadingFinished(tabB, "same-id", 456, day),
    "per-tab request ids are counted independently");
Check(networkLedger.Sites(1, day).SequenceEqual(new[] { ("youtube.com", 456L), ("cdn.kick.com", 123L) }),
    "tracker stores response host only and counts encoded transfer bytes");
tracker.RequestStarted(tabA, "redirect-id", "http://example.com/start");
tracker.ResponseReceived(tabA, "redirect-id", "http://example.com/start", false, false);
Check(tracker.LoadingFinished(tabA, "redirect-id", 50, day), "redirect response bytes are counted");
tracker.RequestStarted(tabA, "redirect-id", "https://cdn.example.com/final");
tracker.ResponseReceived(tabA, "redirect-id", "https://cdn.example.com/final", false, false);
Check(tracker.LoadingFinished(tabA, "redirect-id", 75, day), "final response after redirect is counted independently");
Check(networkLedger.Sites(1, day).Any(site => site == ("example.com", 50L))
    && networkLedger.Sites(1, day).Any(site => site == ("cdn.example.com", 75L)),
    "redirect hops with reused CDP request IDs get distinct ledger entries");
tracker.RequestStarted(tabA, "cached", "https://kick.com/cached");
tracker.RequestServedFromCache(tabA, "cached");
Check(!tracker.LoadingFinished(tabA, "cached", 999, day) && networkLedger.Total(1, day) == 579,
    "cached response is excluded");
tracker.RequestStarted(tabA, "redirect-id", "https://old.example/start");
tracker.ResponseReceived(tabA, "redirect-id", "https://old.example/start", false, false);
Check(tracker.LoadingFinished(tabA, "redirect-id", 111, day), "redirect response is counted");
tracker.RequestStarted(tabA, "redirect-id", "https://new.example/final");
Check(tracker.LoadingFinished(tabA, "redirect-id", 222, day), "final response sharing the CDP request ID is also counted");
Check(networkLedger.Sites(1, day).Any(site => site == ("old.example", 111L))
    && networkLedger.Sites(1, day).Any(site => site == ("new.example", 222L))
    && networkLedger.Total(1, day) == 912,
    "redirect hops retain separate host totals despite CDP request ID reuse");
tracker.RequestStarted(tabA, "failed", "https://kick.com/fail");
Check(tracker.LoadingFailed(tabA, "failed") && tracker.PendingCount == 0,
    "failed requests release pending state");
tracker.RequestStarted(tabA, "left-open", "https://kick.com/pending");
tracker.RequestStarted(tabB, "left-open", "https://youtube.com/pending");
tracker.ClearTab(tabA);
Check(tracker.PendingCount == 1, "closing a tab clears only its pending requests");

Directory.Delete(root, true);
Console.WriteLine(failed == 0 ? "ALL PASSED" : $"{failed} FAILED");
return failed;
