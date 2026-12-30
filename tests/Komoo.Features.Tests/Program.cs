using System.Text;
using Komoo.Core.Security;
using Komoo.Core.Subtitles;
using Komoo.Core.Usage;

var failed = 0;
void Check(bool ok, string name) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) failed++; }
bool Throws<T>(Action a) where T : Exception { try { a(); return false; } catch (T) { return true; } }
var root = Directory.CreateTempSubdirectory("komoo-features").FullName;

// Network usage
var day = new DateTime(2026, 12, 30, 12, 0, 0);
var ledger = new UsageLedger(Path.Combine(root, "usage.json"));
var tracker = new NetworkUsageTracker(ledger, () => day);
void Start(string tab, string id, string url, string extra = "") =>
    tracker.Handle(tab, "Network.requestWillBeSent", $"{{\"requestId\":\"{id}\",\"request\":{{\"url\":\"{url}\"}}{extra}}}");
void End(string tab, string id, int bytes) =>
    tracker.Handle(tab, "Network.loadingFinished", $"{{\"requestId\":\"{id}\",\"encodedDataLength\":{bytes}}}");

Start("a", "1", "https://Kick.com/x?token=secret"); End("a", "1", 1000); End("a", "1", 1000);
Start("b", "1", "https://kick.com/y"); End("b", "1", 50);
Check(ledger.Total(1, day) == 1050, "two tabs with the same request id are both counted, repeats are not");
Start("a", "2", "https://kick.com/c"); tracker.Handle("a", "Network.requestServedFromCache", "{\"requestId\":\"2\"}"); End("a", "2", 999);
Start("a", "3", "https://kick.com/d"); tracker.Handle("a", "Network.responseReceived", "{\"requestId\":\"3\",\"response\":{\"url\":\"https://kick.com/d\",\"fromServiceWorker\":true}}"); End("a", "3", 999);
Start("a", "4", "https://kick.com/e"); tracker.Handle("a", "Network.loadingFailed", "{\"requestId\":\"4\"}"); End("a", "4", 999);
Start("a", "5", "data:text/html,x"); End("a", "5", 999);
Check(ledger.Total(1, day) == 1050, "cache, service worker, failed and non-web requests add nothing");
Start("a", "6", "http://old.example/");
Start("a", "6", "https://new.example/", ",\"redirectResponse\":{\"encodedDataLength\":200}");
End("a", "6", 300);
var sites = ledger.Sites(1, day);
Check(sites.Any(s => s is ("old.example", 200)) && sites.Any(s => s is ("new.example", 300)), "redirect hops count under their own host");
Start("c", "1", "https://kick.com/open"); tracker.CloseTab("c");
Check(tracker.PendingCount == 0, "closing a tab forgets its open requests");
for (var i = 0; i < 2500; i++) Start("d", "n" + i, "https://kick.com/");
Check(tracker.PendingCount <= 2000, "unfinished requests are bounded");
tracker.Handle("a", "Network.loadingFinished", "not json");
tracker.Handle("a", "Network.loadingFinished", "[1]");
Check(true, "bad events are ignored");
ledger.Save();
Check(!File.ReadAllText(Path.Combine(root, "usage.json")).Contains("secret"), "no address details are stored");

// Password vault
var vaultPath = Path.Combine(root, "vault.bin");
const string Master = "correct horse battery";
var page = new Uri("https://kick.com/login");
using (var vault = PasswordVault.Create(vaultPath, Master))
{
    vault.Add(page, "kareem", "s3cret-pass!", "note");
    vault.Add(page, "kareem", "newer-pass!");
    Check(vault.Entries.Count == 1 && vault.Entries[0].Password == "newer-pass!", "same site and user is updated, not duplicated");
}
var raw = Encoding.Latin1.GetString(File.ReadAllBytes(vaultPath));
Check(!raw.Contains("newer-pass") && !raw.Contains("kareem") && !raw.Contains("kick.com"), "nothing is readable in the file");
Check(Throws<VaultLockedException>(() => PasswordVault.Unlock(vaultPath, "wrong password!!")), "wrong master password is refused");
var opened = PasswordVault.Unlock(vaultPath, Master);
Check(opened.FindForPage(new("https://kick.com/other")).Count == 1, "same origin fills");
Check(new[] { "http://kick.com/", "https://evil-kick.com/", "https://kick.com.evil.net/", "https://sub.kick.com/", "https://kick.com:8443/", "https://k\u0456ck.com/" }
    .All(u => opened.FindForPage(new(u)).Count == 0), "http, look-alike, subdomain and other ports get nothing");
opened.Dispose();
Check(Throws<ObjectDisposedException>(() => _ = opened.Entries), "locked vault gives nothing");
var bytes = File.ReadAllBytes(vaultPath); bytes[^1] ^= 1; File.WriteAllBytes(vaultPath, bytes);
Check(Throws<VaultLockedException>(() => PasswordVault.Unlock(vaultPath, Master)), "altered file is refused");
Check(Throws<IOException>(() => PasswordVault.Create(vaultPath, Master)), "existing vault is never overwritten");
Check(Throws<ArgumentException>(() => PasswordVault.Create(Path.Combine(root, "v2"), "short")), "short master password is refused");

// Subtitles
var srt = "\uFEFF1\r\n00:00:01,000 --> 00:00:02,500\r\nمرحبا\r\nسطر تاني\r\n\r\n2\r\n00:00:03,000 --> 00:00:04,000\r\nbye\r\n";
var cues = SubtitleFile.Parse(srt);
Check(cues.Count == 2 && cues[0].Text == "مرحبا\nسطر تاني" && cues[0].End == TimeSpan.FromMilliseconds(2500), "SRT with Arabic is read");
var vtt = SubtitleFile.Parse("WEBVTT\n\nNOTE hi\n\nintro\n00:01.5 --> 00:02.000 align:start\nhello\n");
Check(vtt.Count == 1 && vtt[0].Start == TimeSpan.FromMilliseconds(1500), "VTT without hours, with settings, is read");
Check(SubtitleFile.Parse(SubtitleFile.WriteSrt(cues)).SequenceEqual(cues) && SubtitleFile.Parse(SubtitleFile.WriteVtt(cues)).SequenceEqual(cues), "writing and reading back keeps everything");
var shifted = SubtitleFile.Shift(cues, TimeSpan.FromSeconds(-2.7));
Check(shifted.Count == 1 && shifted[0].Start == TimeSpan.FromMilliseconds(300), "delay moves cues and drops those before zero");
Check(SubtitleFile.Parse("junk\n00:99:00,000 --> 00:99:01,000\nx\n").Count == 0, "damaged timing is skipped");

Directory.Delete(root, true);
Console.WriteLine(failed == 0 ? "ALL PASSED" : $"{failed} FAILED");
return failed;
