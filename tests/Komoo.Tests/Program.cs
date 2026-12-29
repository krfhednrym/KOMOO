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
r = DataFolder.Resolve(store, s, P("data"), P("fallback"));
Check(r.MoveFailed && r.Folder == P("moved") && s.PendingDataFolder == P("moved/inner"), "nested move is refused and remains pending");
Check(store.Load().PendingDataFolder == P("moved/inner"), "failed move request is persisted for retry");
s.PendingDataFolder = null;
store.Save(s);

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
