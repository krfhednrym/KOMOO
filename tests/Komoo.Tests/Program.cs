using Komoo.Core;

var failed = 0;
void Check(bool ok, string name) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) failed++; }

var root = Directory.CreateTempSubdirectory("komoo").FullName;
string P(string n) => Path.Combine(root, n);
var store = new SettingsStore(P("cfg/settings.json"));

Check(store.Load().Language == "ar", "default language is Arabic");
store.Save(new AppSettings { Language = "en" });
Check(store.Load().Language == "en", "settings round-trip");
File.WriteAllText(P("cfg/settings.json"), "{broken");
Check(store.Load().Language == "ar" && File.Exists(P("cfg/settings.json.broken")), "broken settings are kept aside");

var s = new AppSettings();
var r = DataFolder.Resolve(store, s, P("data"), P("fallback"));
Check(r.Folder == P("data") && !r.UsingFallback, "preferred data folder is used");

Directory.CreateDirectory(P("data/browser"));
File.WriteAllText(P("data/browser/a.txt"), "hello");
s.PendingDataFolder = P("moved");
r = DataFolder.Resolve(store, s, P("data"), P("fallback"));
Check(r.Folder == P("moved") && File.ReadAllText(P("moved/browser/a.txt")) == "hello", "data moves and is verified");
Check(File.Exists(P("data/browser/a.txt")), "old data is not deleted");

s.PendingDataFolder = P("moved/inner");
store.Save(s); // Persist the user's request before the next launch/retry.
r = DataFolder.Resolve(store, s, P("data"), P("fallback"));
Check(r.MoveFailed && r.Folder == P("moved") && s.PendingDataFolder is null
    && s.LastFailedDataFolder == P("moved/inner"), "nested move is refused and marked failed without retrying every launch");
Check(!DataFolder.CanMoveTo(Path.GetPathRoot(root)!, P("drive-root-child")), "drive-root containment is detected");
Check(!DataFolder.CanMoveTo("bad\0path", P("invalid-path-target")), "invalid migration paths are rejected safely");
Check(store.Load().PendingDataFolder is null
    && store.Load().LastFailedDataFolder == P("moved/inner"), "failed move state is persisted without a pending retry");

// A user can explicitly cancel a queued move before restarting the app.
var queued = new AppSettings { DataFolder = P("data"), PendingDataFolder = P("cancel-target") };
store.Save(queued);
Check(DataFolder.CancelPendingMove(store, queued) && queued.PendingDataFolder is null
    && store.Load().PendingDataFolder is null, "queued data-folder move can be canceled and persisted");
Check(!DataFolder.CancelPendingMove(store, queued), "canceling with no queued move is harmless");

// Simulate a crash after promotion but before the new path was saved.
Directory.CreateDirectory(P("recovery-source"));
Directory.CreateDirectory(P("recovery-target"));
File.WriteAllText(P("recovery-source/state.db"), "same-data");
File.WriteAllText(P("recovery-target/state.db"), "same-data");
var recovery = new AppSettings
{
    DataFolder = P("recovery-source"),
    PendingDataFolder = P("recovery-target")
};
r = DataFolder.Resolve(store, recovery, P("unused"), P("fallback"));
Check(!r.MoveFailed && r.Folder == P("recovery-target") && recovery.PendingDataFolder is null,
    "completed migration is recovered after restart");

// Never adopt a non-empty destination whose contents differ from the source.
Directory.CreateDirectory(P("mismatch-source"));
Directory.CreateDirectory(P("mismatch-target"));
File.WriteAllText(P("mismatch-source/state.db"), "source");
File.WriteAllText(P("mismatch-target/state.db"), "different");
var mismatch = new AppSettings
{
    DataFolder = P("mismatch-source"),
    PendingDataFolder = P("mismatch-target")
};
r = DataFolder.Resolve(store, mismatch, P("unused"), P("fallback"));
Check(r.MoveFailed && r.Folder == P("mismatch-source")
    && mismatch.PendingDataFolder is null
    && mismatch.LastFailedDataFolder == P("mismatch-target")
    && File.ReadAllText(P("mismatch-target/state.db")) == "different",
    "mismatched destination is preserved and not retried automatically");

// Bundled extension copy: fixed destination, replaced only when the manifest changes.
Check(!ExtensionFiles.Sync(P("no-extension"), P("ext-copy")), "missing extension is reported");
Directory.CreateDirectory(P("ext-src/rules"));
File.WriteAllText(P("ext-src/manifest.json"), "v1");
File.WriteAllText(P("ext-src/rules/old.json"), "1");
Check(ExtensionFiles.Sync(P("ext-src"), P("ext-copy")) && File.Exists(P("ext-copy/rules/old.json")), "extension is copied");
File.WriteAllText(P("ext-copy/browser-made"), "x");
Check(ExtensionFiles.Sync(P("ext-src"), P("ext-copy")) && File.Exists(P("ext-copy/browser-made")), "same version is left alone");
File.Delete(P("ext-src/rules/old.json"));
File.WriteAllText(P("ext-src/manifest.json"), "v2");
Check(ExtensionFiles.Sync(P("ext-src"), P("ext-copy")) && !File.Exists(P("ext-copy/rules/old.json")), "old extension files do not pile up");

File.WriteAllText(P("blocker"), "");
s.DataFolder = P("blocker/x");
r = DataFolder.Resolve(store, s, P("data"), P("fallback"));
Check(r.UsingFallback && s.DataFolder == P("blocker/x"), "missing drive falls back and keeps the choice");

Check(AddressInput.Resolve("kick.com").AbsoluteUri == "https://kick.com/", "bare host opens");
Check(AddressInput.Resolve("http://a.example/x").Scheme == "http", "explicit http kept");
Check(AddressInput.Resolve("hello world").Host == "www.google.com", "words search Google");
Check(AddressInput.Resolve("javascript:alert(1)").Host == "www.google.com", "script address is not executed");
Check(Texts.All.Values.All(t => t.Ar.Length > 0 && t.En.Length > 0), "every text has both languages");

Directory.Delete(root, true);
Console.WriteLine(failed == 0 ? "ALL PASSED" : $"{failed} FAILED");
return failed;
