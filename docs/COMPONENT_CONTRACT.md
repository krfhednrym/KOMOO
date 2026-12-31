# KOMOO Component Contract — Draft for Implementation

**Status:** Architecture contract proposal. It is not implemented merely because this document exists.  
**Baseline:** `main` at `abb01a840bd9490f91efc58739ca60ba227dbac1`; verify the host/API version again before coding.

## 1. Component types

KOMOO must distinguish runtime types instead of treating every extension as a DLL:

| Type | Runtime | Appropriate use | Isolation |
|---|---|---|---|
| `browser-extension` | Chromium extension package (Manifest V3 where supported) loaded through the browser host | uBlock Origin Lite, uKick-derived Kick tools, page-level helpers | Browser profile/extension permissions; host bridge only through explicit messages |
| `helper-process` | Existing upstream executable launched and supervised by the host adapter | aria2, yt-dlp, FFmpeg tools, mpv where CLI mode is appropriate | Separate process; bounded arguments, environment, working directory, cancellation and logs |
| `native-library` | Native library loaded by a narrow adapter | libmpv or another upstream SDK when process/API constraints require it | Treat as process-bound; do not promise safe hot-unload; restart host/component when required |
| `managed-adapter` | Small trusted .NET adapter implementing the versioned KOMOO contract | UI integration, settings bridge, host-specific WebView2/CDP glue | Trusted code only; signed package and compatibility checks; never put a generic engine here |
| `data-pack` | Validated static content/rules/models metadata | homepage data, filter lists, language/resource packs | Data-only parser; schema validation and size limits |

A component may contain multiple payloads, but its manifest must enumerate each payload and runtime explicitly. A browser extension is not the same thing as a native plugin. Chrome Web Store compatibility must be reported per API/permission and tested; never claim universal compatibility.

## 2. Stable host contract

The host exposes a versioned, documented contract only. Initial contract responsibilities:

- `IKomooComponent`: component identity, lifecycle start/stop, health, capability declaration.
- `IKomooHostServices`: data-root/path service, structured logging, localization, settings store, diagnostics, safe process launcher, and capability-gated browser/tab messaging.
- `IKomooComponentUi`: declarative contribution points (toolbar command, settings page, panel/menu item) with stable IDs and host-owned placement. Components cannot replace shell navigation or inject arbitrary WPF windows without an explicit trusted capability.
- `IKomooComponentLifecycle`: install/stage, validate, activate, disable, rollback, uninstall and data migration hooks.
- `IKomooComponentHealth`: readiness, degraded state, last error and restart recommendation.

The above are proposed interface responsibilities, not existing interfaces. Before implementing, map them against `ComponentRuntimeRegistry`, `IComponentRuntimeHandler`, `ComponentUpdateManager` and current MainWindow wiring. Extend/reuse existing code; do not create a parallel manager.

## 3. Manifest shape (schema v1 proposal)

A signed catalog manifest describes a component release. Each archive also contains a component-local manifest. Example:

```json
{
  "schemaVersion": 1,
  "id": "komoo.downloader",
  "displayName": "Downloader",
  "description": "aria2-based download component",
  "componentVersion": "1.0.0",
  "hostApi": { "minimum": "1.0", "maximum": "1.x" },
  "runtime": {
    "type": "helper-process",
    "entryPoint": "runtime/aria2c.exe",
    "architecture": ["x64"],
    "minimumOs": "Windows 10"
  },
  "upstream": {
    "repository": "https://github.com/aria2/aria2",
    "version": "1.37.0",
    "commit": "<exact-upstream-commit>",
    "license": "GPL-2.0-or-later",
    "notices": ["THIRD-PARTY-NOTICES.txt"]
  },
  "payload": {
    "url": "https://example.invalid/komoo.downloader-1.0.0.zip",
    "size": 12345678,
    "sha256": "<sha256>"
  },
  "dependencies": [],
  "permissions": ["process.launch:aria2c"],
  "contributes": ["downloads.command", "downloads.panel"],
  "data": { "root": "components/komoo.downloader/data", "preserveOnUninstall": true },
  "update": { "channel": "stable", "rollback": true, "requiresHostRestart": false }
}
```

The example URL/hash/commit are placeholders, not release values. A real catalog must reject placeholders, unknown runtime types, invalid IDs, unpinned upstreams, unsupported host API ranges, untrusted URLs and undeclared payloads.

The current `ComponentUpdateManager` manifest schema is different. Do not silently change it or break existing package readers. Plan an explicit schema migration/version negotiation and tests before implementation.

## 4. Package and path layout

Install immutable versions under the configured data root (D: by default in this user's setup):

```text
<KOMOO_DATA>/
  components/
    <component-id>/
      versions/
        <version>/
          component.json
          payload...
      active.json
      state.json
      data/
      logs/
      staging/
```

- The active pointer selects one immutable version directory.
- Updates download to staging, verify signature/hash/size/schema/compatibility, inspect archive paths, then atomically switch the active pointer.
- Never overwrite the currently active payload in place.
- Rollback switches the pointer to a retained verified version and runs declared migration/recovery logic.
- Disable must stop helper processes and detach browser extensions safely; it must preserve component data.
- Uninstall removes package versions only after confirmation; data removal is a separate explicit action.
- Logs must redact URLs, credentials, tokens and private query strings.

## 5. Permissions and failure containment

Permissions are declared, reviewed and granted by the host; they are not self-authorizing. Initial capability families:

- `process.launch:<approved-entry>`
- `browser.extension:<approved-profile>`
- `browser.tab-message:<declared-origin-pattern>`
- `network:<declared-hosts>`
- `filesystem.read/write:<component-owned-path>`
- `ui.contribute:<declared-contribution-id>`

Unknown permissions fail closed. Components cannot write outside their owned data/package directories unless the user grants a specific capability. Helper processes receive only required arguments/environment; do not pass secrets on command lines. A failed optional component must not prevent host startup or other components. The manager must time-bound startup/shutdown and expose actionable health/error status.

This is a capability policy boundary, not a claim that Windows process isolation alone is a complete sandbox. For untrusted third-party code, do not load managed/native code in-process; require a stronger OS isolation design or reject it.

## 6. Independent lifecycle requirements

Each component has independent:
- install/discovery and installed/available version;
- enable/disable and startup policy;
- settings, permissions and owned data;
- update channel and update/rollback history;
- health/logs and uninstall action.

Core updates remain separate. An extension update must not require a full KOMOO installer unless a documented host contract change requires it. A component that needs host restart must declare that before installation. Dependencies must be version-constrained and resolved before activation; dependency failure must leave the prior active version intact.

## 7. Acceptance gates before any feature migration

1. Manifest schema validation and signature verification tests (including tamper, unknown key, downgrade and expired/unsupported host).
2. Safe archive extraction tests (zip-slip, duplicate paths, symlinks/reparse points, oversized expansion, path traversal).
3. Stage/activate/rollback/restart tests using a disposable component.
4. Enable/disable/uninstall data-preservation tests.
5. Helper-process supervision tests (missing executable, crash, hung process, cancellation, restart, secret redaction).
6. Browser-extension install/remove/re-enable tests against the actual WebView2 runtime and profile.
7. Host startup remains healthy when a component is missing, corrupt, incompatible or crashes.
8. Exact installed-app update validation; CI success alone is not user-device acceptance.

## 8. Migration order based on current source audit

1. Reuse and extend `ComponentUpdateManager` and `ComponentRuntimeRegistry`; do not create a second updater.
2. Move aria2 runtime from `AppContext.BaseDirectory/tools/aria2c.exe` to a separately signed `komoo.downloader` helper-process package. Preserve aria2 itself; keep only a thin adapter/queue if upstream CLI does not provide the required persistence/UI.
3. Move uKick-derived package from the app tools folder to a separately versioned `komoo.kick-tools` browser-extension package. Preserve its upstream source, notices and documented modifications.
4. Move uBlock Origin Lite into a separately versioned `komoo.adblock` browser-extension package; only activate after signed feed and WebView2 compatibility are proven.
5. Evaluate TubeSize source modules for `komoo.usage-monitor`; keep WebView2 CDP glue only where required by host integration.
6. Add mpv/libmpv and yt-dlp/FFmpeg only after upstream source/ABI/license/package comparison is complete.
7. Evaluate subtitle/translation tools and local runtime as separate components; do not combine all media functions into one monolith.

## 9. Non-goals

- No custom download, media playback, extraction, codec, subtitle, translation or adblocking engine where suitable upstream code exists.
- No blanket promise of Chrome Web Store compatibility.
- No arbitrary third-party DLL loading in the host as the default extension model.
- No full Chromium/Brave fork as a default path.
- No merge, release or user test request based on this document alone.
