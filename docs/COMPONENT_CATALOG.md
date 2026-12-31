# KOMOO Component Catalog & Integration Map

Authoritative inventory of independently managed capabilities. Keep synchronized with actual source and exact PR/release state. A planned design or UI stub is not an integrated component.

## Required record per component
- ID / display name and user need / acceptance criteria
- Upstream candidates, official repository and selection/rejection rationale
- Exact selected release/tag/commit or package version
- License, provenance, notices, modifications and redistribution/source obligations
- Exact reusable source directories/files, APIs/CLI, assets and dependencies
- Integration boundary, host contract, adapter, process/runtime and UI entry points
- Settings, permissions, owned data paths and migration rules
- Install, enable/disable, update, rollback, uninstall and unsupported actions
- Exact commit/build validation; automated and user verification separately
- Status and blockers

## Initial inventory
This is a starting inventory from existing project records, not proof that target component architecture is complete. Verify main and active PR heads before changing status.

| Component | Existing upstream / implementation evidence | Architecture concern | Required next action |
|---|---|---|---|
| Browser host | WPF + WebView2 in current candidate; project records say it is not Brave | Host-level runtime; Brave-derived foundation requirement remains unresolved in prior records | Compare open-source browser embedding/fork options and document feasibility; do not relabel WebView2 as Brave |
| Downloader | aria2 1.37.0 pinned in PR #32 records; source archive and GPL notice packaged | Verify exact current integration and independent component lifecycle | Audit actual files/package boundary; document adapter, upstream pin and lifecycle |
| Kick tools | Trimmed uKick 4.0.0.0 derivative, Apache-2.0, pinned commit 1f8549494986ee0d1f548dda85ad6c0e45c004cb in PR #32 records | Upstream extension plus first-party bridge; verify independent lifecycle integration | Preserve provenance; map package, bridge, UI toggle and lifecycle |
| Network usage monitor | WebView2 CDP tracking described in PR #32 records | First-party capability; check reusable upstream options | Research candidates; retain only necessary custom glue if no suitable upstream exists |
| Ad/tracker blocking | uBlock Origin Lite integration described in older feature records | Verify exact package and independent lifecycle on current branch | Pin provenance, permissions, package and update path |
| Player/media | libmpv, yt-dlp and FFmpeg appear in earlier architecture proposal only | Mention in proposal does not mean integrated | Research/select actual upstream components; do not create playback/extraction engines |
| Subtitles/translation | No complete component established in current records | Planned only | Compare existing extraction, translation and local-model adapters before implementation |
| Extension manager | Component framework mentioned in prior feature records | General Chrome extension import/compatibility incomplete | Verify runtime support per extension; do not claim blanket Chrome compatibility |

## Audit queue
1. Inspect main and active PRs for every substantial first-party engine.
2. Search upstream alternatives and record candidates, licenses, reusable source and dependency footprint.
3. Identify duplicated/monolithic services and components lacking independent lifecycle controls.
4. Produce prioritized migration plan preserving working behavior and user data.
5. Update inventory only with exact code and test evidence.


## Source-level integration map from the 2026-12-31 main audit

These are observed paths in main at `abb01a840bd9490f91efc58739ca60ba227dbac1`. They describe current code placement, not user-verified operation.

### downloader — `komoo.downloader`
- **Upstream:** aria2 1.37.0; GPL-2.0-or-later. Exact pin and binary hash are recorded in the existing download-engine/build records.
- **Upstream engine:** external `aria2c.exe`; no transfer engine should be rewritten.
- **Current adapter/UI:** `src/Komoo.Core/Downloads/Aria2Downloader.cs`, `src/Komoo.Core/Downloads/DownloadQueue.cs`, `src/Komoo.App/DownloadManagerWindow.cs`.
- **Current coupling:** executable path is `AppContext.BaseDirectory/tools/aria2c.exe`; UI creates the queue directly. This is host-install scoped, not a separately provisioned component.
- **Target boundary:** separate package/runtime containing aria2 binary, pinned metadata, license notices and config; host-side adapter calls its documented CLI/API. Queue persistence/settings must be owned by component or exposed through a stable downloader contract.
- **Lifecycle:** generic component updater exists, but aria2 is not shown as a component in the current signed feed. Independent update/rollback is not established.

### kick-tools — `komoo.kick-tools`
- **Upstream:** berkaygediz/uKick, exact source commit `1f8549494986ee0d1f548dda85ad6c0e45c004cb`; Apache-2.0.
- **Source/build map:** `tools/KickExtension/Build-KickTools.ps1` checks out the upstream repository and copies its `chromium/` tree, preserving LICENSE/README and a source manifest. It removes selected background/popup/options/native-messaging integrations, restricts host permissions to Kick HTTPS domains, and disables upstream auto-quality/TV redirect to avoid overlap with KOMOO playback behavior.
- **Runtime/UI:** `src/Komoo.App/WebView2ExtensionRuntimeHandler.cs` is the generic WebView2 loader; `src/Komoo.App/MainWindow.cs` registers and toggles the Kick handler.
- **Current coupling:** MainWindow points at `AppContext.BaseDirectory/tools/kick-tools`; the extension is not loaded from the generic component store. Its lifecycle is separate only through a first-party persisted toggle, not proven independent package updates/rollback.
- **Target:** ship as a signed, separately versioned Kick component; keep the host bridge small and explicit.

### usage-monitor — `komoo.usage-monitor`
- **Upstream source:** TubeSize_Extension, MIT; HLS parser/estimation adaptation already recorded in `docs/DEPENDENCIES_AND_LICENSES.md` (commit `3cf8e20`).
- **Current first-party paths:** `src/Komoo.Core/Usage/NetworkUsageTracker.cs`, `UsageLedger.cs`, `HlsEstimator.cs`, `src/Komoo.App/WebView2UsageAdapter.cs`, `UsageMonitorWindow.cs`.
- **Boundary:** CDP/WebView2-specific byte collection is a host adapter; data model, UI and estimation need an upstream source-level comparison against TubeSize. Never label estimates as measured bytes.
- **Target:** separate Usage component with independent settings/history, host adapter contract and versioned package. Audit TubeSize permissions/privacy before reusing its broader extension logic.

### adblock — `komoo.adblock`
- **Upstream:** uBlock Origin Lite, GPL-3.0; exact version and upstream archive hash are recorded in `release/components/manifest-draft.json`.
- **Current runtime:** `src/Komoo.App/WebView2ExtensionRuntimeHandler.cs`, registered from `MainWindow.cs`.
- **Current packaging/config concern:** release tree includes notices, but manifest is draft; `src/Komoo.App/ComponentUpdateConfiguration.cs` has no pinned public key configured. The update window reports that signed downloads are disabled until the feed/key are configured.
- **Target:** independently signed package with verified install/update/disable/rollback and tested WebView2 API compatibility. Do not count the earlier probe as full ad-block acceptance.

### component update infrastructure — host service, not a feature extension
- **Current paths:** `src/Komoo.Core/Updates/ComponentUpdateManager.cs`, `ComponentRuntimeRegistry.cs`, `ComponentContentStore.cs`, `src/Komoo.App/ComponentUpdatesWindow.cs`, `ComponentUpdateConfiguration.cs`.
- **Observed capabilities:** signed manifest/package verification, per-component version history, enable/disable, rollback, and runtime handler hooks are implemented in source. The update UI explicitly distinguishes local-only management from unavailable signed downloads when public-key configuration is absent.
- **Important limitation:** the registry is a handler interface, not yet a complete generic extension SDK with permissions, UI contribution API, process supervision/isolation, dependency resolver, crash containment or a general-purpose component runtime.
- **Target:** evolve this host service into the stable SDK/lifecycle manager; do not put feature engines in it.

### missing/under-specified components
- **Browser foundation:** WebView2 currently hosts tabs; no independent browser component and no blanket Chrome extension compatibility. Candidate comparison is in `docs/REUSE_MIGRATION_AUDIT.md`.
- **Player:** no integrated player component established in main. mpv/libmpv is a candidate only.
- **Media extraction:** no yt-dlp component established in main. Candidate only.
- **Subtitles/translation:** PR #34 source is not wired into UI per its own PR description; Subtitle Edit and whisper.cpp are candidates only.


## Component contract follow-up — 2026-12-31

See [COMPONENT_CONTRACT.md](COMPONENT_CONTRACT.md) for the draft runtime-type split, host API responsibilities, manifest v1 proposal, D:-root package layout, capability permissions, failure-containment rules, lifecycle requirements and migration order. This is a proposal for implementation review, not a claim that the contract exists in code. It explicitly reuses the existing component updater/registry rather than creating a parallel updater and distinguishes browser extensions, helper processes, native libraries, managed adapters and data packs.
