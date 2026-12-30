using System.Text;
using Komoo.Core.Security;
using Komoo.Core.Subtitles;

var failed = 0;
void Check(bool ok, string name) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) failed++; }
void WriteAuthenticatedVault(string path, byte[] salt, byte[] key, string json)
{
    var header = Encoding.UTF8.GetBytes("KMVT1").Concat(salt).ToArray();
    var nonce = System.Security.Cryptography.RandomNumberGenerator.GetBytes(12);
    var plain = Encoding.UTF8.GetBytes(json);
    var cipher = new byte[plain.Length];
    var tag = new byte[16];
    using (var aes = new System.Security.Cryptography.AesGcm(key, 16))
        aes.Encrypt(nonce, plain, cipher, tag, header);
    File.WriteAllBytes(path, [.. header, .. nonce, .. tag, .. cipher]);
    System.Security.Cryptography.CryptographicOperations.ZeroMemory(plain);
    System.Security.Cryptography.CryptographicOperations.ZeroMemory(cipher);
}
bool Throws<T>(Action a) where T : Exception { try { a(); return false; } catch (T) { return true; } }
bool ThrowsSaveFailure(Action a) { try { a(); return false; } catch (Exception e) when (e is UnauthorizedAccessException or IOException) { return true; } }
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
var keyField = typeof(PasswordVault).GetField("_key", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
var saltField = typeof(PasswordVault).GetField("_salt", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
var testKey = ((byte[])keyField.GetValue(opened)!).ToArray();
var testSalt = ((byte[])saltField.GetValue(opened)!).ToArray();
var nullEntryPath = Path.Combine(root, "null-entry.bin");
WriteAuthenticatedVault(nullEntryPath, testSalt, testKey, "[null]");
Check(Throws<VaultLockedException>(() => PasswordVault.Unlock(nullEntryPath, Master)),
    "authenticated vault with a null credential entry is rejected");
var invalidOriginPath = Path.Combine(root, "invalid-origin.bin");
WriteAuthenticatedVault(invalidOriginPath, testSalt, testKey,
    """[{"Id":"11111111-1111-1111-1111-111111111111","Origin":"https://kick.com.evil.net/","Username":"u","Password":"p","Notes":"","UpdatedUtc":"2026-12-30T20:00:00Z"}]""");
Check(Throws<VaultLockedException>(() => PasswordVault.Unlock(invalidOriginPath, Master)),
    "authenticated vault with a non-canonical origin is rejected");
System.Security.Cryptography.CryptographicOperations.ZeroMemory(testKey);
System.Security.Cryptography.CryptographicOperations.ZeroMemory(testSalt);
(opened.Entries as ICollection<Credential>)?.Let(c => { try { c.Clear(); } catch (NotSupportedException) { } });
Check(opened.Entries.Count == 1, "callers cannot change the vault through the returned list");
Directory.CreateDirectory(vaultPath + ".tmp"); // makes the next save fail
Check(ThrowsSaveFailure(() => opened.Add(page, "second", "another-pass!")), "a failed save is reported");
Check(opened.Entries.Count == 1, "a failed save leaves the open vault as it is on disk");
Directory.Delete(vaultPath + ".tmp");
Check(opened.FindForPage(new("https://kick.com/other")).Count == 1, "same origin fills");
Check(new[] { "http://kick.com/", "https://evil-kick.com/", "https://kick.com.evil.net/", "https://sub.kick.com/", "https://kick.com:8443/", "https://k\u0456ck.com/" }
    .All(u => opened.FindForPage(new(u)).Count == 0), "http, look-alike, subdomain and other ports get nothing");
opened.Dispose();
Check(Throws<ObjectDisposedException>(() => _ = opened.Entries), "locked vault gives nothing");
var bytes = File.ReadAllBytes(vaultPath); bytes[^1] ^= 1; File.WriteAllBytes(vaultPath, bytes);
Check(Throws<VaultLockedException>(() => PasswordVault.Unlock(vaultPath, Master)), "altered file is refused");
var oversizedPath = Path.Combine(root, "oversized-vault.bin");
using (var oversized = File.Create(oversizedPath)) oversized.SetLength(16 * 1024 * 1024 + 1);
Check(Throws<VaultLockedException>(() => PasswordVault.Unlock(oversizedPath, Master)), "oversized vault is rejected before reading/decryption");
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
var longTimestamp = SubtitleFile.Parse("1\n30:00:00,123 --> 30:00:02,456\nlate cue\n");
Check(longTimestamp.Count == 1 && longTimestamp[0].Start == TimeSpan.FromHours(30) + TimeSpan.FromMilliseconds(123)
    && SubtitleFile.Parse(SubtitleFile.WriteSrt(longTimestamp)).SequenceEqual(longTimestamp),
    "subtitle timestamps beyond 24 hours parse and round-trip");

var blocks = "WEBVTT\n\nNOTE draft\n00:00:09.000 --> 00:00:10.000\nhidden\n\nSTYLE\n00:00:11.000 --> 00:00:12.000\n::cue {}\n\n00:00:01.000 --> 00:00:02.000\nshown\n";
var kept = SubtitleFile.Parse(blocks);
Check(kept.Count == 1 && kept[0].Text == "shown", "timing-like lines inside NOTE and STYLE are not cues");
Directory.Delete(root, true);
Console.WriteLine(failed == 0 ? "ALL PASSED" : $"{failed} FAILED");
return failed;

static class Ext { public static void Let<T>(this T value, Action<T> action) => action(value); }
