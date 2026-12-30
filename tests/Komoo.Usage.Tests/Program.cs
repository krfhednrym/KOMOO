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
