# KOMOO — Existing Repository Audit & Migration Plan

**Audit date:** 2026-12-31  
**Audited baseline:** `main` at `abb01a840bd9490f91efc58739ca60ba227dbac1` (repository tree inspected); open PR/branch inventory checked on the same date.  
**User-reported acceptance state:** the user states that none of the already delivered functionality is actually working for them. Exact installed build, reproduction steps, and device logs were not specified in that statement. Treat this as a serious global user report, not as a cloud-runner reproduction and not as proof that every source-level test failed. No feature may be described to the user as working solely because code exists or CI passed.

## Executive conclusion

The current repository is **not yet the intended extension-based product**. It is a WPF/WebView2 host with many first-party feature classes and some embedded upstream engines/extensions. There is a component update mechanism, but the target is only partially realized: data-only components and a specifically coded WebView2 extension handler exist; a general extension SDK/runtime, broad component isolation, and verified independent production update/signing path are not established by the inspected main tree.

The immediate correction is not to add more first-party feature code. Freeze feature expansion, reconcile branches/PRs, establish the host/component contract, and migrate each capability to a pinned upstream implementation with only the necessary adapter/UI.

## What the source tree actually contains

| Area | Evidence in inspected main | What is reused vs first-party | Audit finding / migration action |
|---|---|---|---|
| Windows host/browser | `src/Komoo.App/MainWindow.cs`, WPF, `Microsoft.Web.WebView2` package | WebView2 is an upstream browser control; tab/session/UI orchestration is first-party | Not a Brave-based browser. Evaluate Chromium/CEF/other embeddable browser foundations before extending browser-specific features. Do not promise full Chrome extension compatibility from WebView2. |
| Downloads | `Aria2Downloader.cs` starts external `aria2c.exe`; `DownloadQueue.cs` persists and schedules; `DownloadManagerWindow.cs` is WPF UI | The actual transfer engine is upstream aria2; queue orchestration, persistence, UI, validation are first-party | This is not a downloader engine rewritten from zero, but it is coupled directly to the host and fixed path `AppContext.BaseDirectory/tools/aria2c.exe`. Move aria2 behind a separately versioned Downloader component with manifest, health, settings, data ownership, enable/disable/update/rollback. Audit whether existing queue code should remain a thin adapter or be replaced by upstream queue features. |
| Kick tools | `tools/KickExtension/Build-KickTools.ps1` fetches pinned uKick commit `1f8549494986ee0d1f548dda85ad6c0e45c004cb`, copies its Chromium extension source, preserves license/README and makes documented modifications | Substantial upstream uKick reuse; build script performs adaptation | Good example of upstream-first packaging. Still needs independent component lifecycle and live Kick/user validation. Keep modifications minimal and documented; do not rebuild these capabilities in C#. |
| Kick playback memory | `src/Komoo.App/KickPlaybackMemory.cs` and integration in MainWindow | First-party browser-page glue/state | Research whether a suitable maintained open-source extension/library already provides each behavior. Keep only KOMOO-specific state/adapter if no reusable upstream component exists; isolate it as its own extension. |
| Network usage | `NetworkUsageTracker.cs`, `UsageLedger.cs`, `WebView2UsageAdapter.cs`, `HlsEstimator.cs` | Tracker/ledger/CDP adapter are first-party; HLS estimation explicitly adapts TubeSize MIT code | Existing implementation is not a standalone upstream component. Compare TubeSize's complete modules and other reusable analytics libraries; port/host the smallest compatible pieces. Preserve measured-vs-estimated distinction. Isolate as Usage component. |
| Ad/tracker blocking | `WebView2ExtensionRuntimeHandler.cs`; release tree has adblock license/notice, while manifest is explicitly `manifest-draft.json` | uBlock Origin Lite is upstream extension | Main does not establish a production-signed, live-updatable package path merely by containing the handler and notices. Verify package availability, manifest, signature/public key configuration, actual enable/disable, and WebView2 compatibility. Keep as a standalone extension. |
| Component updates | `ComponentUpdateManager.cs`, `ComponentRuntimeRegistry.cs`, `ComponentContentStore.cs`, `ComponentUpdatesWindow.cs` | First-party update/orchestration framework | This is infrastructure, not proof of a general plugin host. Verify package verification, install staging, activation, rollback, UI, and real installed-app update path. Add a stable SDK and generic lifecycle contract before adding more components. |
| Media player / extraction | No player/yt-dlp/FFmpeg integration appears in the inspected main source tree | Earlier docs mention libmpv/yt-dlp/FFmpeg, but those references alone are not integration | Not established as implemented. Research mpv/libmpv, yt-dlp and suitable UI/interop wrappers; choose component boundaries and licenses before coding. |
| Subtitles / translation | No complete subtitle/translation component appears in inspected main tree; PR #34 says its subtitle files are not wired to UI | No verified reusable engine integrated | Research existing open-source subtitle extraction/translation tools and local-model runtimes. Do not write extraction/translation engines from scratch. |
| General browser extensions | WebView2-specific extension handler exists | WebView2 API only | This is not a general Chrome Web Store extension manager. Define support tiers and test individual extension APIs/permissions; do not claim blanket compatibility. |

## Existing code that must not be mistaken for a completed component platform

1. The component updater's data model and signed manifest validation are useful foundations, but data-only JSON content loading is not equivalent to loading arbitrary independent feature components.
2. `IComponentRuntimeHandler` is a narrow activation hook. It does not by itself provide a stable third-party component SDK, process isolation, permission enforcement, crash supervision, or generic UI contribution model.
3. The adblock handler is explicitly WebView2-specific. It is not a universal extension runtime.
4. A button/window in `MainWindow` is a host UI surface, not proof that the corresponding feature engine works.
5. `AppContext.BaseDirectory/tools/aria2c.exe` binds the downloader engine to the application installation directory. It should be provisioned/updated by the Downloader component under the selected data/component root, not treated as a core executable dependency.
6. The existing first-party queue, browser orchestration and telemetry code must be reviewed individually. Reuse only thin host adapters and KOMOO-specific behavior; replace substantial generic engines with upstream implementations when a suitable one exists.

## Open PR/branch reconciliation required before code migration

The repository contains many stale or stacked branches. Do not merge by branch name or assume that a PR's stated test result applies to its current head.

- **PR #39** — architecture/prompt correction. Documentation-only, currently the policy branch. It must be merged before new implementation work is accepted.
- **PR #26** — portable-to-managed Velopack transition; 280 commits and stacked history. Its PR description reports Windows-runner install/update/delta/rollback validation on a specific earlier commit. Inspect exact current head and dependencies; do not merge its whole history blindly.
- **PR #37** — fix for combined candidate, based on PR #26 branch; mergeable at audit time but still not main. Reconcile with #26 and inspect exact changed files.
- **PR #38** — download queue repair stacked on #37; draft and not independently mergeable into main. Preserve its Windows filename and queue-ID fixes, but integrate only after parent chain review.
- **PR #34** — password vault/subtitle files, explicitly not wired into UI according to its own description. Do not count these as completed product features.
- **PR #11** — adblock probe only; it does not change the app and its description says not to merge before review.
- Historical branches for browser, downloader, updater, usage, Kick and integrated candidates exist. Compare each with main and one another; select specific commits/files, not whole unrelated branches.

## Prioritized migration plan

### P0 — Stop false completion and establish baseline
- Keep user's global non-working report in `docs/TESTING_REGISTER.md` and `KNOWN_ISSUES.md` without inventing a build number.
- Make the Foundation Prompt mandatory in both the master prompt and AI session instructions.
- Reconcile PR #39; merge only after the user approves the policy change.
- Create a truthful feature inventory: source exists / upstream source pinned / package built / UI wired / automated test / user verified — each separate.

### P1 — Stable host/component platform
- Define versioned component manifest and SDK contract (IDs, host API compatibility, dependencies, permissions, owned paths, settings, commands/UI contributions, health).
- Implement generic discovery, staging, integrity/signature verification, enable/disable, uninstall, rollback, crash/failure isolation and independent updates.
- Keep core and component update channels separate; default component/data/cache/download paths to the configured D: data root.
- Add contract tests for lifecycle transitions and failure isolation before migrating features.

### P2 — Migrate existing upstream-backed capabilities
1. Downloader: provision pinned aria2 as a Downloader component; keep a thin queue/UI adapter; independent update and rollback.
2. Kick tools: package the pinned uKick-derived extension as a Kick component with provenance; keep only required KOMOO bridges as adapter code.
3. Ad blocking: package pinned uBlock Origin Lite as an independent component only after signature and WebView2 runtime acceptance are proven.
4. Usage monitor: compare/reuse TubeSize source modules and keep only host-specific CDP adapter/ledger if necessary; clearly separate measured bytes from HLS estimates.
5. Kick playback state: upstream search first; isolate any unavoidable KOMOO-specific bridge.

### P3 — Select missing capabilities from upstream projects
- Browser foundation and extension ecosystem.
- Media player / extraction / codecs.
- Subtitle extraction and translation.
- Other requested features only after a candidate/license/compatibility map exists.

For each P2/P3 item, add a completed candidate comparison and exact source-level integration map to `docs/COMPONENT_CATALOG.md` before implementation. Do not start custom engine development without the user's explicit approval.

## Acceptance gates

- No new substantial first-party feature engine.
- Every component has upstream provenance and a pinned version.
- Each feature is independently controllable and updateable; rollback/limitations are truthful.
- A component failure does not take down KOMOO or other components.
- Exact release artifact and installed-app lifecycle are tested on CI; user's device verification is recorded separately.
- No new user test request until the coherent baseline and stable update path are ready.

## Audit limitations

This is a source-tree and project-record audit, not an execution of the Windows GUI. No Windows machine was available in this session. No feature is declared functionally working or broken by this audit alone; the user's report remains the authoritative user-facing acceptance signal until a precise build/scenario is provided.
