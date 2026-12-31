using Komoo.Core;
using Komoo.Core.Updates;

var failed = 0;
void Check(bool ok, string name) { Console.WriteLine((ok ? "PASS " : "FAIL ") + name); if (!ok) failed++; }

var root = Directory.CreateTempSubdirectory("komoo").FullName;
string P(string n) => Path.Combine(root, n);
var store = new SettingsStore(P("cfg/settings.json"));

Check(store.Load().Language == "ar", "default language is Arabic");
var defaultSettings = new AppSettings();
Check(defaultSettings.MemorySaverEnabled && defaultSettings.MemorySaverIdleMinutes == 15,
    "memory saver is enabled by default with a conservative 15-minute idle threshold");
Check(defaultSettings.KickMonitorEnabled, "Kick Monitor is enabled by default");
Check(defaultSettings.KickEnhancerEnabled, "KOMOO Kick Tools is enabled by default");
store.Save(new AppSettings { Language = "en", KickMonitorEnabled = false, KickEnhancerEnabled = false });
Check(store.Load().Language == "en" && !store.Load().KickMonitorEnabled
    && !store.Load().KickEnhancerEnabled, "Kick Monitor and Kick Tools preferences round-trip");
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
var shortcutSettingsStore = new SettingsStore(P("cfg/shortcuts-settings.json"));
var shortcutSettings = new AppSettings();
shortcutSettings.HomeShortcuts = [new HomeShortcut { Title = "Docs", Url = "https://example.org/docs" }];
shortcutSettings.HomeShortcutsCustomized = true;
shortcutSettingsStore.Save(shortcutSettings);
var reloadedShortcutSettings = shortcutSettingsStore.Load();
Check(reloadedShortcutSettings.HomeShortcuts.Count == 1
    && reloadedShortcutSettings.HomeShortcuts[0].Title == "Docs"
    && reloadedShortcutSettings.HomeShortcutsCustomized,
    "custom homepage shortcuts persist in settings");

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

File.WriteAllText(P("blocker"), "");
s.DataFolder = P("blocker/x");
r = DataFolder.Resolve(store, s, P("data"), P("fallback"));
Check(r.UsingFallback && s.DataFolder == P("blocker/x"), "missing drive falls back and keeps the choice");

Check(AddressInput.Resolve("kick.com").AbsoluteUri == "https://kick.com/", "bare host opens");
Check(AddressInput.Resolve("http://a.example/x").Scheme == "http", "explicit http kept");
Check(AddressInput.Resolve("hello world").Host == "www.google.com", "words search Google");
Check(AddressInput.Resolve("javascript:alert(1)").Host == "www.google.com", "script address is not executed");
Check(Texts.All.Values.All(t => t.Ar.Length > 0 && t.En.Length > 0), "every text has both languages");

// M3 browser state: tabs, bookmarks, and history persist without accepting executable schemes.
var browserStore = new BrowserStateStore(P("browser/state.json"));
var browserState = new BrowserState
{
    Tabs =
    [
        new BrowserTabState { Url = "https://example.com/", Title = "Example" },
        new BrowserTabState { Url = "about:blank", Title = "New tab", IsPinned = true },
        new BrowserTabState { Url = "javascript:alert(1)", Title = "Unsafe" }
    ],
    ActiveTabIndex = 99,
    Bookmarks = [new BookmarkEntry { Title = "Example", Url = "https://example.com/" },
                 new BookmarkEntry { Title = "Unsafe", Url = "file:///secret.txt" }],
    History = [new HistoryEntry { Title = "Example", Url = "https://example.com/" },
               new HistoryEntry { Title = "Unsafe", Url = "data:text/html,unsafe" }]
};
browserStore.Save(browserState);
var restoredBrowser = browserStore.Load();
Check(restoredBrowser.Tabs.Count == 2 && restoredBrowser.Tabs[0].Url == "https://example.com/"
    && restoredBrowser.Tabs[1].IsPinned, "browser tabs persist and unsafe schemes are discarded");
Check(restoredBrowser.ActiveTabIndex == 1, "active tab index is clamped safely");
Check(restoredBrowser.Bookmarks.Count == 1 && restoredBrowser.History.Count == 1,
    "bookmarks and history persist with only web URLs");

// Corrupt browser state is preserved for diagnosis and replaced with a safe empty state.
File.WriteAllText(P("browser/state.json"), "{broken");
var recoveredBrowser = browserStore.Load();
Check(recoveredBrowser.Tabs.Count == 1 && Directory.GetFiles(P("browser"), "state.json.*.broken").Length == 1,
    "corrupt browser state is backed up and safely reset");

File.WriteAllText(P("browser/state.json"), "{corrupt again");
_ = browserStore.Load();
Check(Directory.GetFiles(P("browser"), "state.json.*.broken").Length == 2,
    "a later corrupt version receives its own backup instead of reusing an older one");

var duplicateTabId = Guid.NewGuid();
File.WriteAllText(P("browser/state.json"), System.Text.Json.JsonSerializer.Serialize(new BrowserState
{
    Tabs =
    [
        new BrowserTabState { Id = duplicateTabId, Url = "https://one.example/" },
        new BrowserTabState { Id = duplicateTabId, Url = "https://two.example/" }
    ]
}));
var normalizedDuplicates = browserStore.Load();
Check(normalizedDuplicates.Tabs.Select(tab => tab.Id).Distinct().Count() == 2,
    "duplicate tab identifiers in valid JSON are repaired before creating WebView2 instances");

File.WriteAllText(P("browser/schema.json"), "{\"Tabs\":null,\"Bookmarks\":null,\"History\":null}");
var schemaStore = new BrowserStateStore(P("browser/schema.json"));
var schemaRecovery = schemaStore.Load();
Check(schemaRecovery.Tabs.Count == 1 && Directory.GetFiles(P("browser"), "schema.json.*.broken").Length == 1,
    "valid JSON with an invalid browser-state schema is backed up before recovery");

 // A read failure must not be converted into an empty state that a later Save could
 // write over the user's existing data. A directory at the state-file path simulates
 // an inaccessible/unreadable state entry across Windows and Unix runners.
Directory.CreateDirectory(P("browser/blocked-state.json"));
var blockedReadFailed = false;
try { _ = new BrowserStateStore(P("browser/blocked-state.json")).Load(); }
catch (Exception e) when (e is IOException or UnauthorizedAccessException) { blockedReadFailed = true; }
Check(blockedReadFailed && Directory.Exists(P("browser/blocked-state.json")),
    "browser state read failures propagate instead of returning a saveable empty state");

var now = DateTime.UtcNow;
var idleTab = new BrowserTabState { LastActiveUtc = now - TimeSpan.FromMinutes(20) };
var noActivity = new TabRuntimeActivity();
Check(MemorySaverPolicy.ShouldSuspend(idleTab, Guid.NewGuid(), now, TimeSpan.FromMinutes(10), noActivity),
    "memory saver suspends an inactive eligible tab");
Check(!MemorySaverPolicy.ShouldSuspend(idleTab, idleTab.Id, now, TimeSpan.FromMinutes(10), noActivity),
    "memory saver never suspends the active tab");
idleTab.IsPinned = true;
Check(!MemorySaverPolicy.ShouldSuspend(idleTab, Guid.NewGuid(), now, TimeSpan.FromMinutes(10), noActivity),
    "memory saver never suspends pinned tabs");
idleTab.IsPinned = false;
idleTab.IsProtected = true;
Check(!MemorySaverPolicy.ShouldSuspend(idleTab, Guid.NewGuid(), now, TimeSpan.FromMinutes(10), noActivity),
    "memory saver respects protected tabs");
idleTab.IsProtected = false;
Check(!MemorySaverPolicy.ShouldSuspend(new BrowserTabState { LastActiveUtc = idleTab.LastActiveUtc, IsSuspended = true },
    Guid.NewGuid(), now, TimeSpan.FromMinutes(10), noActivity), "memory saver does not re-suspend an already suspended tab");
Check(!MemorySaverPolicy.ShouldSuspend(idleTab, Guid.NewGuid(), now, TimeSpan.FromMinutes(10),
    new TabRuntimeActivity { IsPlayingMedia = true }), "memory saver protects media playback");
Check(!MemorySaverPolicy.ShouldSuspend(idleTab, Guid.NewGuid(), now, TimeSpan.FromMinutes(10),
    new TabRuntimeActivity { IsAudible = true }), "memory saver protects audible tabs");
Check(!MemorySaverPolicy.ShouldSuspend(idleTab, Guid.NewGuid(), now, TimeSpan.FromMinutes(10),
    new TabRuntimeActivity { HasActiveDownload = true }), "memory saver protects active downloads");
idleTab.MemorySaverEnabled = false;
Check(!MemorySaverPolicy.ShouldSuspend(idleTab, Guid.NewGuid(), now, TimeSpan.FromMinutes(1), noActivity),
    "memory saver respects a tab-level opt-out");
idleTab.MemorySaverEnabled = true;

var sessionStore = new BrowserStateStore(P("browser/session.json"));
var session = new BrowserSessionManager(sessionStore);
var firstTab = session.State.Tabs[0];
firstTab.LastActiveUtc = DateTime.UtcNow - TimeSpan.FromHours(1);
sessionStore.Save(session.State);
var firstTabLastUseBeforeOpen = firstTab.LastActiveUtc;
var secondTab = session.OpenTab("https://example.org/", "Example Org");
Check(secondTab is not null && session.State.ActiveTabIndex == 1,
    "opening a tab selects and persists it");
Check(firstTab.LastActiveUtc > firstTabLastUseBeforeOpen,
    "opening a new tab records when the previously active tab was last used");
secondTab!.LastActiveUtc = DateTime.UtcNow - TimeSpan.FromHours(1);
sessionStore.Save(session.State);
var secondTabLastUseBeforeSwitch = secondTab.LastActiveUtc;
Check(session.SelectTab(firstTab.Id) && secondTab.LastActiveUtc > secondTabLastUseBeforeSwitch,
    "switching tabs records last activity for the tab being left");
Check(session.SelectTab(secondTab.Id), "switching back to the second tab succeeds");
Check(session.UpdateTab(secondTab!.Id, "https://example.org/docs", "Docs"),
    "tab navigation updates its saved URL and title");
Check(session.SetMemorySaverEnabled(secondTab.Id, false)
    && !session.State.Tabs.Single(t => t.Id == secondTab.Id).MemorySaverEnabled,
    "per-tab memory saver preference is persisted");
Check(session.SetMemorySaverEnabled(secondTab.Id, true)
    && session.State.Tabs.Single(t => t.Id == secondTab.Id).MemorySaverEnabled,
    "per-tab memory saver can be re-enabled");

Check(session.SetPinned(secondTab.Id, true) && session.State.Tabs.Single(t => t.Id == secondTab.Id).IsPinned,
    "pin state is persisted for a tab");
Check(session.SetProtected(secondTab.Id, true) && session.State.Tabs.Single(t => t.Id == secondTab.Id).IsProtected,
    "protection state is persisted for a tab");

var activityBeforeSnapshot = session.State.Tabs.Single(t => t.Id == secondTab.Id).LastActiveUtc;
Check(session.UpdateTabSnapshot(secondTab.Id, "https://example.org/snapshot", "Snapshot")
    && session.State.Tabs.Single(t => t.Id == secondTab.Id).LastActiveUtc == activityBeforeSnapshot,
    "background tab snapshot updates URL/title without resetting inactivity");
Check(session.SetSuspended(secondTab.Id, true)
    && session.State.Tabs.Single(t => t.Id == secondTab.Id).IsSuspended,
    "suspended state is persisted");

var restoredFlags = new BrowserSessionManager(sessionStore);
Check(restoredFlags.State.Tabs.Single(t => t.Id == secondTab.Id).IsPinned
    && restoredFlags.State.Tabs.Single(t => t.Id == secondTab.Id).IsProtected
    && restoredFlags.State.Tabs.Single(t => t.Id == secondTab.Id).IsSuspended,
    "pinned, protected and suspended flags survive a browser session restart");
Check(!session.UpdateTab(secondTab.Id, "javascript:alert(1)", "Unsafe"),
    "tab navigation rejects executable schemes");
Check(session.SelectTab(firstTab.Id) && session.State.ActiveTabIndex == 0,
    "selecting a tab updates the active tab");
session.RecordVisit("https://example.org/docs", "Docs", now);
session.RecordVisit("file:///private.txt", "Private", now);
Check(session.SearchHistory("docs").Count == 1,
    "history records web visits and supports text search");
var historyId = session.State.History.Single().Id;
Check(session.RemoveHistoryEntry(historyId) && session.State.History.Count == 0,
    "individual history entries can be deleted");
session.RecordVisit("https://example.org/again", "Again");
session.ClearHistory();
Check(session.State.History.Count == 0, "browsing history can be cleared");
Check(session.AddBookmark("https://example.org/docs", "Docs", "Work")
    && !session.AddBookmark("https://example.org/docs", "Duplicate"),
    "bookmarks are persisted without duplicate URLs");
var savedBookmark = session.State.Bookmarks.Single();
Check(session.UpdateBookmark(savedBookmark.Id, "Edited docs", "https://example.org/updated", "Work")
    && session.State.Bookmarks.Single().Title == "Edited docs"
    && session.State.Bookmarks.Single().Folder == "Work",
    "bookmarks can be edited without losing their identity");
Check(session.RemoveBookmark(savedBookmark.Id) && session.State.Bookmarks.Count == 0,
    "bookmarks can be removed");
var secondTabLastUseBeforeClose = secondTab.LastActiveUtc;
Check(session.CloseTab(firstTab.Id) && session.State.Tabs.Count == 1
    && session.State.ActiveTabIndex == 0 && secondTab.LastActiveUtc > secondTabLastUseBeforeClose,
    "closing the active tab selects the next tab and refreshes its activity timestamp");
Check(session.CloseTab(secondTab.Id) && session.State.Tabs.Count == 1
    && session.State.Tabs[0].Url == "about:blank",
    "closing the final tab creates a safe new tab");
var reopenedSession = new BrowserSessionManager(sessionStore);
Check(reopenedSession.State.Tabs.Count == 1 && reopenedSession.State.Tabs[0].Url == "about:blank",
    "browser session survives a manager restart");


// Signed, manifest-driven component update: no app package replacement is involved.
using var componentSigningKey = System.Security.Cryptography.ECDsa.Create(
    System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
byte[] componentPackageBytes;
using (var packageStream = new MemoryStream())
{
    using (var zip = new System.IO.Compression.ZipArchive(
        packageStream, System.IO.Compression.ZipArchiveMode.Create, true))
    {
        var entry = zip.CreateEntry("shortcuts.json");
        using var writer = new StreamWriter(entry.Open());
        writer.Write("""{"items":[{"title":"Example","url":"https://example.com"}]}""");
    }
    componentPackageBytes = packageStream.ToArray();
}
var componentPackageHash = Convert.ToHexString(
    System.Security.Cryptography.SHA256.HashData(componentPackageBytes));
byte[] MakeComponentManifest(string minimumAppVersion, string? packageSha256 = null, long? packageSizeOverride = null, string componentVersion = "1.0.0", string? releaseNotes = null, string componentId = "shortcuts", bool requiresRuntimeHandler = false) =>
    System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new
    {
        schemaVersion = 1,
        appId = "KOMOO",
        minimumAppVersion,
        maximumAppVersion = (string?)null,
        components = new[]
        {
            new
            {
                id = componentId,
                version = componentVersion,
                minimumAppVersion = "0.1.0",
                maximumAppVersion = (string?)null,
                releaseNotes,
                requiresRuntimeHandler,
                packageUrl = $"https://updates.example/{componentId}-1.0.0.zip",
                packageSize = packageSizeOverride ?? componentPackageBytes.LongLength,
                sha256 = packageSha256 ?? componentPackageHash
            }
        }
    });
var componentManifestBytes = MakeComponentManifest("0.1.0", releaseNotes: "Initial shortcuts");
var componentManifestSignature = Convert.ToBase64String(
    componentSigningKey.SignData(componentManifestBytes, System.Security.Cryptography.HashAlgorithmName.SHA256));

// Runtime-required executable components must never be marked active without their adapter.
Check(!ComponentRuntimeRegistry.IsRegistered("adblock"),
    "runtime-required component probe starts without an adblock handler");
var runtimeRequiredManifest = MakeComponentManifest(
    "0.1.0", componentId: "adblock", requiresRuntimeHandler: true);
var runtimeRequiredSignature = Convert.ToBase64String(
    componentSigningKey.SignData(runtimeRequiredManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
using (var missingRuntimeHttp = new HttpClient(new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(runtimeRequiredManifest) },
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentPackageBytes) })))
{
    var missingHandlerRejected = false;
    try
    {
        await new ComponentUpdateManager(missingRuntimeHttp).ApplyAsync(
            new Uri("https://updates.example/manifest.json"), runtimeRequiredSignature,
            componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("runtime-required-store"));
    }
    catch (Exception error) when (error.ToString().Contains("requires a registered runtime handler"))
    {
        missingHandlerRejected = true;
    }
    Check(missingHandlerRejected
        && !File.Exists(P("runtime-required-store/adblock/active.json")),
        "required runtime component install fails closed and never leaves an active pointer without a handler");
}

var runtimeRequiredRoot = P("runtime-required-local-store");
var runtimeRequiredVersion = P("runtime-required-local-store/adblock/1.0.0");
Directory.CreateDirectory(Path.Combine(runtimeRequiredVersion, "content"));
File.WriteAllText(Path.Combine(runtimeRequiredVersion, "component.json"),
    System.Text.Json.JsonSerializer.Serialize(new ComponentUpdatePackage
    {
        Id = "adblock", Version = "1.0.0", MinimumAppVersion = "0.1.0",
        PackageUrl = "https://updates.example/adblock-1.0.0.zip",
        PackageSize = componentPackageBytes.LongLength, Sha256 = componentPackageHash,
        RequiresRuntimeHandler = true
    }, new System.Text.Json.JsonSerializerOptions
    {
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
    }));
File.WriteAllText(P("runtime-required-local-store/adblock/active.json"),
    """{"version":"1.0.0","enabled":true}""");
var missingHandlerEnableRejected = false;
try { await ComponentUpdateManager.SetComponentEnabledAsync(runtimeRequiredRoot, "adblock", false); }
catch (Exception error) when (error.ToString().Contains("requires a registered runtime handler"))
{
    missingHandlerEnableRejected = true;
}
Check(missingHandlerEnableRejected
    && ComponentUpdateManager.GetComponentState(runtimeRequiredRoot, "adblock").Enabled,
    "required runtime component cannot be disabled or enabled in metadata without its live handler");

var missingHandlerUninstallRejected = false;
try { await ComponentUpdateManager.UninstallComponentAsync(runtimeRequiredRoot, "adblock"); }
catch (Exception error) when (error.ToString().Contains("requires a registered runtime handler"))
{
    missingHandlerUninstallRejected = true;
}
Check(missingHandlerUninstallRejected
    && ComponentUpdateManager.GetComponentState(runtimeRequiredRoot, "adblock").ActiveVersion == "1.0.0"
    && Directory.Exists(runtimeRequiredVersion),
    "required runtime component uninstall restores quarantined payload when its handler is missing");
using (var componentHttp = new HttpClient(new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentManifestBytes) },
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentPackageBytes) })))
{
    var componentUpdater = new ComponentUpdateManager(componentHttp);
    var componentResults = await componentUpdater.ApplyAsync(
        new Uri("https://updates.example/manifest.json"),
        componentManifestSignature,
        componentSigningKey.ExportSubjectPublicKeyInfoPem(),
        "0.1.1",
        P("component-store"));
    var activePointer = File.ReadAllText(P("component-store/shortcuts/active.json"));
    Check(componentResults.Count == 1 && componentResults[0].DownloadedBytes == componentPackageBytes.LongLength
        && File.ReadAllText(P("component-store/shortcuts/1.0.0/content/shortcuts.json")).Contains("example.com")
        && activePointer.Contains("1.0.0")
        && ComponentUpdateManager.GetActiveComponentDirectory(P("component-store"), "shortcuts")
            == Path.GetFullPath(P("component-store/shortcuts/1.0.0/content")),
        "signed component update verifies payload and atomically activates independent component version");
}

var homeContentRoot = P("homepage-content-store");
var homeContentDirectory = Path.Combine(homeContentRoot, "homepage", "1.0.0", "content");
Directory.CreateDirectory(homeContentDirectory);
File.WriteAllText(Path.Combine(homeContentRoot, "homepage", "active.json"), """{"version":"1.0.0","enabled":true}""");
File.WriteAllText(Path.Combine(homeContentDirectory, "homepage.json"),
    """{"headingEn":"Updated KOMOO","subtitleEn":"Updated English text","headingAr":"كومو محدث","subtitleAr":"نص عربي محدث"}""");
var defaultHomeContent = new HomePageContent("Default EN", "Default subtitle", "افتراضي", "وصف افتراضي");
var loadedHomeContent = ComponentContentStore.LoadHomePageContent(homeContentRoot, defaultHomeContent);
File.WriteAllText(Path.Combine(homeContentRoot, "homepage", "active.json"), """{"version":"1.0.0","enabled":false}""");
var disabledHomeContent = ComponentContentStore.LoadHomePageContent(homeContentRoot, defaultHomeContent);
File.WriteAllText(Path.Combine(homeContentRoot, "homepage", "active.json"), """{"version":"1.0.0","enabled":true}""");
File.WriteAllText(Path.Combine(homeContentDirectory, "homepage.json"),
    System.Text.Json.JsonSerializer.Serialize(new
    {
        headingEn = new string('x', 101),
        subtitleEn = "Updated English text",
        headingAr = "كومو محدث",
        subtitleAr = "نص عربي محدث"
    }));
var invalidHomeContent = ComponentContentStore.LoadHomePageContent(homeContentRoot, defaultHomeContent);
Check(loadedHomeContent.HeadingEn == "Updated KOMOO" && loadedHomeContent.HeadingAr == "كومو محدث"
    && ReferenceEquals(disabledHomeContent, defaultHomeContent)
    && ReferenceEquals(invalidHomeContent, defaultHomeContent),
    "Home page text component loads bilingual content only while enabled and rejects invalid control text");

var fallbackShortcuts = new[] { new ComponentShortcut("Default", "https://example.org") };
var loadedShortcuts = ComponentContentStore.LoadShortcuts(P("component-store"), fallbackShortcuts);
Check(loadedShortcuts.Count == 1 && loadedShortcuts[0].Title == "Example"
    && loadedShortcuts[0].Url == "https://example.com",
    "enabled shortcut component loads validated JSON content instead of the built-in fallback");

// Install a newer version, then prove rollback selects the retained, compatible prior version.
var newerComponentManifest = MakeComponentManifest("0.1.0", componentVersion: "1.1.0", releaseNotes: "Improved shortcut links");
var newerComponentSignature = Convert.ToBase64String(
    componentSigningKey.SignData(newerComponentManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
using (var newerComponentHttp = new HttpClient(new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(newerComponentManifest) },
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentPackageBytes) })))
{
    var newerResults = await new ComponentUpdateManager(newerComponentHttp).ApplyAsync(
        new Uri("https://updates.example/manifest.json"), newerComponentSignature,
        componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("component-store"));
    Check(newerResults.Count == 1
        && ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts").ActiveVersion == "1.1.0",
        "component updater installs a newer version while retaining the previous version");
    var shortcutHistory = ComponentUpdateManager.GetComponentVersionHistory(P("component-store"), "shortcuts");
    Check(shortcutHistory.Count == 2 && shortcutHistory[0].Version == "1.1.0"
        && shortcutHistory[0].ReleaseNotes == "Improved shortcut links"
        && shortcutHistory[1].Version == "1.0.0"
        && shortcutHistory[1].ReleaseNotes == "Initial shortcuts",
        "component version history exposes retained versions and signed release notes in newest-first order");
}

var installedComponentState = ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts");
var installedComponents = ComponentUpdateManager.GetInstalledComponents(P("component-store"));
Check(installedComponents.Count == 1
    && installedComponents[0].Id == "shortcuts"
    && installedComponents[0].Version == "1.1.0"
    && installedComponents[0].Enabled
    && installedComponents[0].VersionHistory.Count == 2,
    "installed component inventory is available locally without downloading a signed feed");
await ComponentUpdateManager.SetComponentEnabledAsync(P("component-store"), "shortcuts", false);
var disabledShortcuts = ComponentContentStore.LoadShortcuts(P("component-store"), fallbackShortcuts);
Check(ReferenceEquals(disabledShortcuts, fallbackShortcuts)
    && ComponentUpdateManager.GetActiveComponentDirectory(P("component-store"), "shortcuts") is null,
    "disabled component is unavailable through both content and active-directory runtime APIs");
var disabledComponentState = ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts");
var disabledInventory = ComponentUpdateManager.GetInstalledComponents(P("component-store"));
Check(disabledInventory.Count == 1 && !disabledInventory[0].Enabled
    && disabledInventory[0].Version == "1.1.0",
    "local component inventory still shows disabled components and their installed versions");
await ComponentUpdateManager.SetComponentEnabledAsync(P("component-store"), "shortcuts", true);
var reenabledComponentState = ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts");
await ComponentUpdateManager.RollbackComponentAsync(P("component-store"), "shortcuts", "1.0.0", "0.1.1");
Check(installedComponentState.ActiveVersion == "1.1.0" && installedComponentState.Enabled
    && disabledComponentState.ActiveVersion == "1.1.0" && !disabledComponentState.Enabled
    && reenabledComponentState.Enabled && reenabledComponentState.InstalledVersions.Contains("1.0.0")
    && reenabledComponentState.InstalledVersions.Contains("1.1.0")
    && ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts").ActiveVersion == "1.0.0"
    && ComponentUpdateManager.GetActiveComponentDirectory(P("component-store"), "shortcuts") is not null,
    "component can be disabled and re-enabled without deleting its installed files, and compatible rollback activation succeeds");

// Rollback must reject a retained version whose installed content has changed.
var retainedContentFile = P("component-store/shortcuts/1.1.0/content/shortcuts.json");
var retainedOriginalBytes = File.ReadAllBytes(retainedContentFile);
File.AppendAllText(retainedContentFile, "\\nTAMPERED");
var tamperedRollbackRejected = false;
try
{
    await ComponentUpdateManager.RollbackComponentAsync(
        P("component-store"), "shortcuts", "1.1.0", "0.1.1");
}
catch (InvalidDataException) { tamperedRollbackRejected = true; }
Check(tamperedRollbackRejected
    && ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts").ActiveVersion == "1.0.0",
    "rollback rejects modified retained content and preserves the current active pointer");
File.WriteAllBytes(retainedContentFile, retainedOriginalBytes);

// After rolling back, a previously installed, content-hash-verified version can be
// reactivated without downloading its ZIP again.
var beforeReuseState = ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts");
Console.WriteLine($"BEFORE REUSE active={beforeReuseState.ActiveVersion} versions={string.Join(",", beforeReuseState.InstalledVersions)}");
Check(beforeReuseState.ActiveVersion == "1.0.0", "rollback target is active before retained-version reuse");
var reuseHandler = new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(newerComponentManifest) },
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentPackageBytes) });
using (var reuseHttp = new HttpClient(reuseHandler))
{
    var reusedResults = await new ComponentUpdateManager(reuseHttp).ApplyAsync(
        new Uri("https://updates.example/manifest.json"), newerComponentSignature,
        componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("component-store"));
    var reactivatedState = ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts");
    Console.WriteLine($"REUSE DIAGNOSTIC results={reusedResults.Count} requests={reuseHandler.Requests} bytes={(reusedResults.Count > 0 ? reusedResults[0].DownloadedBytes : -1)} active={reactivatedState.ActiveVersion} versions={string.Join(",", reactivatedState.InstalledVersions)} metadata={File.ReadAllText(P("component-store/shortcuts/1.1.0/component.json"))} contentHash={File.ReadAllText(P("component-store/shortcuts/1.1.0/content.sha256"))}");
    Check(reusedResults.Count == 1 && reuseHandler.Requests == 1
        && reusedResults[0].DownloadedBytes == 0 && reactivatedState.ActiveVersion == "1.1.0",
        "component version can be reactivated after rollback by verifying and reusing its retained content without a package download");
}

// The signed manifest can be checked without downloading payloads, and one component can be applied independently.
var multiComponentManifest = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new
{
    schemaVersion = 1,
    appId = "KOMOO",
    minimumAppVersion = "0.1.0",
    maximumAppVersion = (string?)null,
    components = new[]
    {
        new { id = "shortcuts", version = "1.0.0", minimumAppVersion = "0.1.0",
            maximumAppVersion = (string?)null, releaseNotes = "Shortcut refresh",
            packageUrl = "https://updates.example/shortcuts.zip",
            packageSize = componentPackageBytes.LongLength, sha256 = componentPackageHash },
        new { id = "homepage", version = "2.0.0", minimumAppVersion = "0.1.0",
            maximumAppVersion = (string?)null, releaseNotes = "Home content refresh",
            packageUrl = "https://updates.example/homepage.zip",
            packageSize = componentPackageBytes.LongLength, sha256 = componentPackageHash }
    }
});
var multiComponentSignature = Convert.ToBase64String(
    componentSigningKey.SignData(multiComponentManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
var oversizedSignatureHandler = new QueueHttpMessageHandler();
var oversizedSignatureRejected = false;
using (var oversizedSignatureHttp = new HttpClient(oversizedSignatureHandler))
{
    try
    {
        await new ComponentUpdateManager(oversizedSignatureHttp).CheckAsync(
            new Uri("https://updates.example/manifest.json"), new string('A', 20 * 1024),
            componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("oversized-signature-store"));
    }
    catch (InvalidDataException) { oversizedSignatureRejected = true; }
}
Check(oversizedSignatureRejected && oversizedSignatureHandler.Requests == 0,
    "oversized manifest signature is rejected before any network request");

var checkHandler = new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(multiComponentManifest) });
IReadOnlyList<ComponentUpdateAvailability> availability;
using (var checkHttp = new HttpClient(checkHandler))
{
    availability = await new ComponentUpdateManager(checkHttp).CheckAsync(
        new Uri("https://updates.example/manifest.json"), multiComponentSignature,
        componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("selective-store"));
}
Check(availability.Count == 2 && availability.All(item => item.UpdateAvailable)
    && availability[0].Package.Id == "shortcuts" && availability[1].Package.Id == "homepage"
    && checkHandler.Requests == 1,
    "signed component check lists available versions and release notes without downloading component packages");

var oldInstallRoot = P("old-installed-app");
var oldUserDataRoot = P("old-user-data");
Directory.CreateDirectory(oldInstallRoot);
Directory.CreateDirectory(Path.Combine(oldUserDataRoot, "browser"));
File.WriteAllText(Path.Combine(oldInstallRoot, "KOMOO.exe"), "old app binary sentinel");
File.WriteAllText(Path.Combine(oldUserDataRoot, "settings.json"), """{"language":"ar"}""");
File.WriteAllText(Path.Combine(oldUserDataRoot, "browser", "profile.dat"), "browser profile sentinel");

var selectedHandler = new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(multiComponentManifest) },
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentPackageBytes) });
using (var selectedHttp = new HttpClient(selectedHandler))
{
    var selectedResults = await new ComponentUpdateManager(selectedHttp).ApplyComponentAsync(
        new Uri("https://updates.example/manifest.json"), multiComponentSignature,
        componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("selective-store"), "shortcuts");
    Check(selectedResults.Count == 1 && selectedResults[0].ComponentId == "shortcuts"
        && selectedResults[0].DownloadedBytes == componentPackageBytes.LongLength
        && selectedHandler.Requests == 2
        && ComponentUpdateManager.GetActiveComponentDirectory(P("selective-store"), "shortcuts") is not null
        && ComponentUpdateManager.GetActiveComponentDirectory(P("selective-store"), "homepage") is null
        && File.ReadAllText(Path.Combine(oldInstallRoot, "KOMOO.exe")) == "old app binary sentinel"
        && File.ReadAllText(Path.Combine(oldUserDataRoot, "settings.json")) == """{"language":"ar"}"""
        && File.ReadAllText(Path.Combine(oldUserDataRoot, "browser", "profile.dat")) == "browser profile sentinel",
        "older installed app receives exactly one component ZIP while app binary, settings, and browser data remain unchanged");
}

// A corrupt payload must leave the previously active component untouched.
var rollbackComponentRoot = P("rollback-store/shortcuts");
Directory.CreateDirectory(rollbackComponentRoot);
File.WriteAllText(Path.Combine(rollbackComponentRoot, "active.json"), """{"version":"0.9.0"}""");
var badHashManifest = MakeComponentManifest("0.1.0", new string('0', 64));
var badHashSignature = Convert.ToBase64String(
    componentSigningKey.SignData(badHashManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
var badHashRejected = false;
using (var badHashHttp = new HttpClient(new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(badHashManifest) },
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentPackageBytes) })))
{
    try
    {
        await new ComponentUpdateManager(badHashHttp).ApplyAsync(
            new Uri("https://updates.example/manifest.json"),
            badHashSignature,
            componentSigningKey.ExportSubjectPublicKeyInfoPem(),
            "0.1.1",
            P("rollback-store"));
    }
    catch (InvalidDataException) { badHashRejected = true; }
}
Check(badHashRejected && File.ReadAllText(Path.Combine(rollbackComponentRoot, "active.json")).Contains("0.9.0"),
    "component package hash failure preserves the previous active version");

// ZIP path traversal must be rejected without writing outside the component staging root.
byte[] maliciousComponentPackage;
using (var maliciousStream = new MemoryStream())
{
    using (var maliciousZip = new System.IO.Compression.ZipArchive(
        maliciousStream, System.IO.Compression.ZipArchiveMode.Create, true))
    {
        var evilEntry = maliciousZip.CreateEntry("../escape.txt");
        using var evilWriter = new StreamWriter(evilEntry.Open());
        evilWriter.Write("must not escape");
    }
    maliciousComponentPackage = maliciousStream.ToArray();
}
var maliciousHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(maliciousComponentPackage));
var maliciousManifest = MakeComponentManifest("0.1.0", maliciousHash, maliciousComponentPackage.LongLength);
var maliciousSignature = Convert.ToBase64String(
    componentSigningKey.SignData(maliciousManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
var traversalRejected = false;
using (var maliciousHttp = new HttpClient(new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(maliciousManifest) },
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(maliciousComponentPackage) })))
{
    try
    {
        await new ComponentUpdateManager(maliciousHttp).ApplyAsync(
            new Uri("https://updates.example/manifest.json"),
            maliciousSignature,
            componentSigningKey.ExportSubjectPublicKeyInfoPem(),
            "0.1.1",
            P("malicious-component-store"));
    }
    catch (InvalidDataException) { traversalRejected = true; }
}
Check(traversalRejected && !File.Exists(P("malicious-component-store/escape.txt"))
    && ComponentUpdateManager.GetActiveComponentDirectory(P("malicious-component-store"), "shortcuts") is null,
    "component ZIP path traversal is rejected before activation");

// Malformed signed manifests with null component collections must fail as data errors.
var nullComponentsManifest = System.Text.Encoding.UTF8.GetBytes(
    """{"schemaVersion":1,"appId":"KOMOO","minimumAppVersion":"0.1.0","components":null}""");
var nullComponentsSignature = Convert.ToBase64String(
    componentSigningKey.SignData(nullComponentsManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
var nullComponentsRejected = false;
using (var nullManifestHttp = new HttpClient(new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(nullComponentsManifest) })))
{
    try
    {
        await new ComponentUpdateManager(nullManifestHttp).ApplyAsync(
            new Uri("https://updates.example/manifest.json"), nullComponentsSignature,
            componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("null-components-store"));
    }
    catch (InvalidDataException) { nullComponentsRejected = true; }
}
Check(nullComponentsRejected, "component updater rejects a signed manifest with a null component list safely");

// Downgrades are refused before downloading the package.
var downgradeRoot = P("downgrade-store/shortcuts");
Directory.CreateDirectory(downgradeRoot);
File.WriteAllText(Path.Combine(downgradeRoot, "active.json"), """{"version":"1.1.0"}""");
var downgradeHandler = new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentManifestBytes) });
var downgradeRejected = false;
using (var downgradeHttp = new HttpClient(downgradeHandler))
{
    try
    {
        await new ComponentUpdateManager(downgradeHttp).ApplyAsync(
            new Uri("https://updates.example/manifest.json"), componentManifestSignature,
            componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("downgrade-store"));
    }
    catch (InvalidDataException) { downgradeRejected = true; }
}
Check(downgradeRejected && downgradeHandler.Requests == 1,
    "component updater refuses component downgrades before package download");

var invalidSignatureRejected = false;
using (var invalidSignatureHttp = new HttpClient(new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentManifestBytes) })))
{
    try
    {
        await new ComponentUpdateManager(invalidSignatureHttp).ApplyAsync(
            new Uri("https://updates.example/manifest.json"),
            Convert.ToBase64String([1, 2, 3]),
            componentSigningKey.ExportSubjectPublicKeyInfoPem(),
            "0.1.1",
            P("invalid-signature-store"));
    }
    catch (InvalidDataException) { invalidSignatureRejected = true; }
}
Check(invalidSignatureRejected, "component updater rejects an invalid manifest signature before downloading payloads");

var incompatibleManifest = MakeComponentManifest("0.2.0");
var incompatibleSignature = Convert.ToBase64String(
    componentSigningKey.SignData(incompatibleManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
var incompatibleHandler = new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(incompatibleManifest) });
using (var incompatibleHttp = new HttpClient(incompatibleHandler))
{
    var incompatibleRejected = false;
    try
    {
        await new ComponentUpdateManager(incompatibleHttp).ApplyAsync(
            new Uri("https://updates.example/manifest.json"),
            incompatibleSignature,
            componentSigningKey.ExportSubjectPublicKeyInfoPem(),
            "0.1.1",
            P("incompatible-component-store"));
    }
    catch (InvalidDataException) { incompatibleRejected = true; }
    Check(incompatibleRejected && incompatibleHandler.Requests == 1,
        "component updater rejects incompatible app versions before package download");
}

 
// Duplicate component IDs are rejected before any package request.
var duplicateManifest = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new
{
    schemaVersion = 1,
    appId = "KOMOO",
    minimumAppVersion = "0.1.0",
    maximumAppVersion = (string?)null,
    components = new[]
    {
        new { id = "shortcuts", version = "1.0.0", minimumAppVersion = "0.1.0",
            maximumAppVersion = (string?)null, packageUrl = "https://updates.example/a.zip",
            packageSize = componentPackageBytes.LongLength, sha256 = componentPackageHash },
        new { id = "SHORTCUTS", version = "1.0.1", minimumAppVersion = "0.1.0",
            maximumAppVersion = (string?)null, packageUrl = "https://updates.example/b.zip",
            packageSize = componentPackageBytes.LongLength, sha256 = componentPackageHash }
    }
});
var duplicateSignature = Convert.ToBase64String(
    componentSigningKey.SignData(duplicateManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
var duplicateHandler = new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(duplicateManifest) });
var duplicateRejected = false;
using (var duplicateHttp = new HttpClient(duplicateHandler))
{
    try
    {
        await new ComponentUpdateManager(duplicateHttp).ApplyAsync(
            new Uri("https://updates.example/manifest.json"), duplicateSignature,
            componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("duplicate-component-store"));
    }
    catch (InvalidDataException) { duplicateRejected = true; }
}
Check(duplicateRejected && duplicateHandler.Requests == 1,
    "component updater rejects duplicate IDs case-insensitively before package download");

// Inverted compatibility ranges and malformed active pointers fail closed.
var invertedManifest = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new
{
    schemaVersion = 1, appId = "KOMOO", minimumAppVersion = "0.2.0",
    maximumAppVersion = "0.1.0", components = Array.Empty<object>()
});
var invertedSignature = Convert.ToBase64String(
    componentSigningKey.SignData(invertedManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
var invertedRejected = false;
using (var invertedHttp = new HttpClient(new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(invertedManifest) })))
{
    try
    {
        await new ComponentUpdateManager(invertedHttp).ApplyAsync(
            new Uri("https://updates.example/manifest.json"), invertedSignature,
            componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("inverted-range-store"));
    }
    catch (InvalidDataException) { invertedRejected = true; }
}
var malformedPointerRoot = P("malformed-pointer-store/shortcuts");
Directory.CreateDirectory(malformedPointerRoot);
File.WriteAllText(Path.Combine(malformedPointerRoot, "active.json"), "{not-json");
var malformedPointerRejected = false;
try
{
    _ = ComponentUpdateManager.GetActiveComponentDirectory(P("malformed-pointer-store"), "shortcuts");
}
catch (InvalidDataException) { malformedPointerRejected = true; }
var corruptPointerFallback = ComponentContentStore.LoadShortcuts(
    P("malformed-pointer-store"), fallbackShortcuts);
Check(invertedRejected && malformedPointerRejected
    && ReferenceEquals(corruptPointerFallback, fallbackShortcuts),
    "component updater rejects malformed active pointers and shortcut consumer safely falls back to built-in links");

var registryHandler = new RecordingComponentRuntimeHandler("adblock");
ComponentRuntimeRegistry.Register(registryHandler);
var runtimeEnabled = await ComponentRuntimeRegistry.ApplyAsync("adblock", true, P("runtime/adblock/1.0.0/content"));
var runtimeDisabled = await ComponentRuntimeRegistry.ApplyAsync("adblock", false, null);
var runtimeUnregistered = ComponentRuntimeRegistry.Unregister("adblock", registryHandler);
var noRuntimeHandler = await ComponentRuntimeRegistry.ApplyAsync("adblock", false, null);
Check(runtimeEnabled && runtimeDisabled && runtimeUnregistered && !noRuntimeHandler
    && registryHandler.Calls == 2 && registryHandler.LastEnabled == false
    && registryHandler.LastDirectory is null,
    "component runtime registry dispatches live enable/disable and safely reports missing adapters");

// Uninstall removes version payloads and runtime registration while preserving user data/logs.
var uninstallRoot = P("uninstall-store");
var uninstallComponentRoot = Path.Combine(uninstallRoot, "demo.component");
var uninstallVersionRoot = Path.Combine(uninstallComponentRoot, "1.0.0");
Directory.CreateDirectory(Path.Combine(uninstallVersionRoot, "content"));
Directory.CreateDirectory(Path.Combine(uninstallComponentRoot, "data"));
Directory.CreateDirectory(Path.Combine(uninstallComponentRoot, "logs"));
File.WriteAllText(Path.Combine(uninstallVersionRoot, "content", "payload.txt"), "payload");
File.WriteAllText(Path.Combine(uninstallVersionRoot, "component.json"),
    """{"id":"demo.component","version":"1.0.0","minimumAppVersion":"0.1.0"}""");
File.WriteAllText(Path.Combine(uninstallComponentRoot, "active.json"), """{"version":"1.0.0","enabled":true}""");
File.WriteAllText(Path.Combine(uninstallComponentRoot, "data", "settings.json"), "keep-me");
File.WriteAllText(Path.Combine(uninstallComponentRoot, "logs", "component.log"), "keep-log");
var uninstallHandler = new TestComponentRuntimeHandler("demo.component");
ComponentRuntimeRegistry.Register(uninstallHandler);
var uninstallResult = await ComponentUpdateManager.UninstallComponentAsync(uninstallRoot, "demo.component");
Check(uninstallResult
    && !Directory.Exists(uninstallVersionRoot)
    && !File.Exists(Path.Combine(uninstallComponentRoot, "active.json"))
    && File.ReadAllText(Path.Combine(uninstallComponentRoot, "data", "settings.json")) == "keep-me"
    && File.ReadAllText(Path.Combine(uninstallComponentRoot, "logs", "component.log")) == "keep-log"
    && uninstallHandler.UninstallCalls == 1
    && !ComponentRuntimeRegistry.IsRegistered("demo.component"),
    "component uninstall removes payload and live runtime registration while preserving data and logs");

// If the live runtime refuses removal, restore quarantined payloads and keep the active pointer.
var failedUninstallRoot = P("failed-uninstall-store");
var failedUninstallComponentRoot = Path.Combine(failedUninstallRoot, "demo.component");
var failedUninstallVersionRoot = Path.Combine(failedUninstallComponentRoot, "1.0.0");
Directory.CreateDirectory(Path.Combine(failedUninstallVersionRoot, "content"));
File.WriteAllText(Path.Combine(failedUninstallVersionRoot, "component.json"),
    """{"id":"demo.component","version":"1.0.0","minimumAppVersion":"0.1.0"}""");
File.WriteAllText(Path.Combine(failedUninstallComponentRoot, "active.json"), """{"version":"1.0.0","enabled":true}""");
var failedUninstallHandler = new TestComponentRuntimeHandler("demo.component") { FailWhenUninstalling = true };
ComponentRuntimeRegistry.Register(failedUninstallHandler);
var uninstallFailureObserved = false;
try
{
    await ComponentUpdateManager.UninstallComponentAsync(failedUninstallRoot, "demo.component");
}
catch (InvalidOperationException) { uninstallFailureObserved = true; }
var failedUninstallState = ComponentUpdateManager.GetComponentState(failedUninstallRoot, "demo.component");
Check(uninstallFailureObserved
    && Directory.Exists(failedUninstallVersionRoot)
    && failedUninstallState.ActiveVersion == "1.0.0"
    && ComponentRuntimeRegistry.IsRegistered("demo.component"),
    "failed runtime uninstall restores the active payload and retains its registration");
ComponentRuntimeRegistry.Unregister("demo.component", failedUninstallHandler);

var transactionHandler = new TestComponentRuntimeHandler("shortcuts");
ComponentRuntimeRegistry.Register(transactionHandler);
try
{
    transactionHandler.FailWhenEnabled = true;
    var priorVersion = ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts").ActiveVersion;
    var runtimeUpdateManifest = MakeComponentManifest("0.1.0", componentVersion: "1.2.0", releaseNotes: "Runtime rollback test");
    var runtimeUpdateSignature = Convert.ToBase64String(
        componentSigningKey.SignData(runtimeUpdateManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
    var runtimeApplyFailed = false;
    using (var runtimeHttp = new HttpClient(new QueueHttpMessageHandler(
        new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(runtimeUpdateManifest) },
        new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentPackageBytes) })))
    {
        try
        {
            await new ComponentUpdateManager(runtimeHttp).ApplyAsync(
                new Uri("https://updates.example/manifest.json"), runtimeUpdateSignature,
                componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("component-store"));
        }
        catch (InvalidOperationException) { runtimeApplyFailed = true; }
    }
    var failedVersionDirectory = P("component-store/shortcuts/1.2.0");
    Check(runtimeApplyFailed
        && ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts").ActiveVersion == priorVersion
        && !Directory.Exists(failedVersionDirectory),
        "failed component activation restores the old pointer and removes the poisoned inactive version directory");

    transactionHandler.FailWhenEnabled = false;
    var retryHandler = new QueueHttpMessageHandler(
        new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(runtimeUpdateManifest) },
        new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentPackageBytes) });
    using (var retryHttp = new HttpClient(retryHandler))
    {
        var retried = await new ComponentUpdateManager(retryHttp).ApplyAsync(
            new Uri("https://updates.example/manifest.json"), runtimeUpdateSignature,
            componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("component-store"));
        var postRetryState = ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts");
        Console.WriteLine($"RETENTION DIAGNOSTIC results={retried.Count} requests={retryHandler.Requests} active={postRetryState.ActiveVersion} versions={string.Join(",", postRetryState.InstalledVersions)} bytes={(retried.Count > 0 ? retried[0].DownloadedBytes : -1)}");
        Check(retried.Count == 1
            && postRetryState.ActiveVersion == "1.2.0"
            && postRetryState.InstalledVersions.Contains("1.2.0")
            && postRetryState.InstalledVersions.Contains("1.1.0")
            && !postRetryState.InstalledVersions.Contains("1.0.0"),
            "component update retries after activation failure and retains only active plus immediate rollback version");
    }

    await ComponentUpdateManager.SetComponentEnabledAsync(P("component-store"), "shortcuts", false);
    var disabledCall = transactionHandler.LastEnabled == false && transactionHandler.LastContentDirectory is null;
    await ComponentUpdateManager.SetComponentEnabledAsync(P("component-store"), "shortcuts", true);
    Check(disabledCall && transactionHandler.LastEnabled == true
        && transactionHandler.LastContentDirectory is not null
        && Directory.Exists(transactionHandler.LastContentDirectory),
        "component disable/re-enable invokes the live runtime handler with safe active content state");
}
finally
{
    ComponentRuntimeRegistry.Unregister("shortcuts", transactionHandler);
}

// Concurrent update attempts for the same component must serialize before touching its version directory.
var concurrentManifest = MakeComponentManifest("0.1.0", componentVersion: "1.2.0", releaseNotes: "Concurrent update test");
var concurrentSignature = Convert.ToBase64String(
    componentSigningKey.SignData(concurrentManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
var blockingPackageHandler = new BlockingPackageHttpMessageHandler(concurrentManifest, componentPackageBytes);
var secondAttemptHandler = new QueueHttpMessageHandler(
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(concurrentManifest) },
    new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(componentPackageBytes) });
using (var firstConcurrentHttp = new HttpClient(blockingPackageHandler))
using (var secondConcurrentHttp = new HttpClient(secondAttemptHandler))
{
    var firstAttempt = new ComponentUpdateManager(firstConcurrentHttp).ApplyAsync(
        new Uri("https://updates.example/manifest.json"), concurrentSignature,
        componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("concurrent-store"));
    await blockingPackageHandler.PackageRequested.Task.WaitAsync(TimeSpan.FromSeconds(10));
    var secondAttempt = new ComponentUpdateManager(secondConcurrentHttp).ApplyAsync(
        new Uri("https://updates.example/manifest.json"), concurrentSignature,
        componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("concurrent-store"));
    await Task.Delay(100);
    blockingPackageHandler.ReleasePackage();
    var outcomes = await Task.WhenAll(firstAttempt, secondAttempt);
    var concurrentState = ComponentUpdateManager.GetComponentState(P("concurrent-store"), "shortcuts");
    Check(outcomes.Sum(x => x.Count) == 1
        && blockingPackageHandler.Requests == 2
        && secondAttemptHandler.Requests == 1
        && concurrentState.ActiveVersion == "1.2.0",
        "concurrent same-component updates serialize and only one package is downloaded");
}

// Component state changes must share the same per-component gate as updates. Otherwise
// a disable issued during download can be overwritten by the update's stale enabled flag.
var stateRaceManifest = MakeComponentManifest("0.1.0", componentVersion: "1.3.0", releaseNotes: "Disable/update serialization test");
var stateRaceSignature = Convert.ToBase64String(
    componentSigningKey.SignData(stateRaceManifest, System.Security.Cryptography.HashAlgorithmName.SHA256));
var stateRaceHandler = new BlockingPackageHttpMessageHandler(stateRaceManifest, componentPackageBytes);
using (var stateRaceHttp = new HttpClient(stateRaceHandler))
{
    var updateInProgress = new ComponentUpdateManager(stateRaceHttp).ApplyComponentAsync(
        new Uri("https://updates.example/manifest.json"), stateRaceSignature,
        componentSigningKey.ExportSubjectPublicKeyInfoPem(), "0.1.1", P("component-store"), "shortcuts");
    await stateRaceHandler.PackageRequested.Task.WaitAsync(TimeSpan.FromSeconds(10));
    var disableInProgress = ComponentUpdateManager.SetComponentEnabledAsync(
        P("component-store"), "shortcuts", false);
    await Task.Delay(100);
    var disableWaitedForUpdate = !disableInProgress.IsCompleted;
    stateRaceHandler.ReleasePackage();
    await Task.WhenAll(updateInProgress, disableInProgress);
    var finalState = ComponentUpdateManager.GetComponentState(P("component-store"), "shortcuts");
    Check(disableWaitedForUpdate && finalState.ActiveVersion == "1.3.0" && !finalState.Enabled,
        "component disable serializes behind an in-flight update and remains disabled after activation");
}

// A contended per-component gate must return to the caller's UI synchronization context
// before invoking a WebView2 runtime handler.
var syncContext = new InlineTestSynchronizationContext();
var contextHandler = new ContendedContextRuntimeHandler("sync-context-test", syncContext);
ComponentRuntimeRegistry.Register(contextHandler);
try
{
    var firstApply = ComponentRuntimeRegistry.ApplyAsync(
        "sync-context-test", true, P("sync-content"));
    var previousContext = SynchronizationContext.Current;
    SynchronizationContext.SetSynchronizationContext(syncContext);
    Task secondApply;
    try
    {
        secondApply = ComponentRuntimeRegistry.ApplyAsync(
            "sync-context-test", true, P("sync-content"));
    }
    finally
    {
        SynchronizationContext.SetSynchronizationContext(previousContext);
    }

    await Task.Run(() => contextHandler.ReleaseFirstApply());
    await Task.WhenAll(firstApply, secondApply);
    Check(contextHandler.SecondCallSawExpectedContext,
        "contended component runtime gate preserves the UI synchronization context for WebView2 handler invocation");
}
finally
{
    ComponentRuntimeRegistry.Unregister("sync-context-test", contextHandler);
}

Directory.Delete(root, true);
Console.WriteLine(failed == 0 ? "ALL PASSED" : $"{failed} FAILED");
return failed;


sealed class TestComponentRuntimeHandler(string componentId) : IComponentRuntimeHandler
{
    public string ComponentId { get; } = componentId;
    public bool FailWhenEnabled { get; set; }
    public bool FailWhenUninstalling { get; set; }
    public int UninstallCalls { get; private set; }
    public bool? LastEnabled { get; private set; }
    public string? LastContentDirectory { get; private set; }

    public Task ApplyAsync(bool enabled, string? activeContentDirectory, CancellationToken cancellationToken = default)
    {
        LastEnabled = enabled;
        LastContentDirectory = activeContentDirectory;
        if (enabled && FailWhenEnabled)
        {
            FailWhenEnabled = false;
            throw new InvalidOperationException("Synthetic one-time runtime activation failure.");
        }
        return Task.CompletedTask;
    }

    public Task UninstallAsync(CancellationToken cancellationToken = default)
    {
        UninstallCalls++;
        if (FailWhenUninstalling)
            throw new InvalidOperationException("Synthetic runtime uninstall failure.");
        return Task.CompletedTask;
    }
}

sealed class QueueHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<HttpResponseMessage> _responses;

    public QueueHttpMessageHandler(params HttpResponseMessage[] responses)
    {
        _responses = new Queue<HttpResponseMessage>(responses);
    }

    public int Requests { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Requests++;
        if (_responses.Count == 0)
            throw new InvalidOperationException("Unexpected HTTP request in test.");
        return Task.FromResult(_responses.Dequeue());
    }
}


sealed class RecordingComponentRuntimeHandler(string componentId) : IComponentRuntimeHandler
{
    public string ComponentId { get; } = componentId;
    public int Calls { get; private set; }
    public bool LastEnabled { get; private set; }
    public string? LastDirectory { get; private set; }
    public bool FailWhenEnabled { get; set; }

    public Task ApplyAsync(bool enabled, string? activeContentDirectory, CancellationToken cancellationToken = default)
    {
        Calls++;
        LastEnabled = enabled;
        LastDirectory = activeContentDirectory;
        if (enabled && FailWhenEnabled)
            throw new InvalidOperationException("Synthetic runtime activation failure.");
        return Task.CompletedTask;
    }
}


sealed class InlineTestSynchronizationContext : SynchronizationContext
{
    public override void Post(SendOrPostCallback callback, object? state)
    {
        var previous = Current;
        SetSynchronizationContext(this);
        try { callback(state); }
        finally { SetSynchronizationContext(previous); }
    }
}

sealed class ContendedContextRuntimeHandler(
    string componentId,
    SynchronizationContext expectedContext) : IComponentRuntimeHandler
{
    private readonly TaskCompletionSource _firstApply =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _calls;
    public string ComponentId { get; } = componentId;
    public bool SecondCallSawExpectedContext { get; private set; }

    public Task ApplyAsync(bool enabled, string? activeContentDirectory, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Increment(ref _calls) == 1)
            return _firstApply.Task;
        SecondCallSawExpectedContext = ReferenceEquals(SynchronizationContext.Current, expectedContext);
        return Task.CompletedTask;
    }

    public void ReleaseFirstApply() => _firstApply.TrySetResult();
}


sealed class BlockingPackageHttpMessageHandler(byte[] manifest, byte[] package) : HttpMessageHandler
{
    private int _requests;
    private readonly TaskCompletionSource<bool> _release =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource<bool> PackageRequested { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Requests => Volatile.Read(ref _requests);

    public void ReleasePackage() => _release.TrySetResult(true);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var requestNumber = Interlocked.Increment(ref _requests);
        if (requestNumber == 1)
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(manifest) };
        if (requestNumber == 2)
        {
            PackageRequested.TrySetResult(true);
            await _release.Task.WaitAsync(cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(package) };
        }
        throw new InvalidOperationException("Unexpected concurrent component package request.");
    }
}
