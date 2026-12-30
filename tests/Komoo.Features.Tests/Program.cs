using System.Text;
using Komoo.Core.Security;
using Komoo.Core.Subtitles;

var failed = 0;
void Check(bool ok, string name) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) failed++; }
bool Throws<T>(Action a) where T : Exception { try { a(); return false; } catch (T) { return true; } }
var root = Directory.CreateTempSubdirectory("komoo-features").FullName;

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
