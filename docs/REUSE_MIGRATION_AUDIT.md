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


## Initial upstream candidate research — 2026-12-31

This is a research shortlist, not a final adoption decision. Exact release pins, build artifacts, API compatibility and source-level module maps must be completed before implementation.

### Browser foundation and extension ecosystem

| Candidate | Evidence / license | Fit and constraints | Decision |
|---|---|---|---|
| Brave desktop source (`brave/brave-core`, MPL-2.0) | The `brave-browser` repository explicitly says it is not the browser source; `brave-core` contains Brave's Chromium customizations, patches and build tooling. Its initialization fetches Chromium source, described as tens of GB. | Closest to the requested Brave-like product and integrated privacy stack, but building/forking it is a major browser distribution project, not a small WPF control. Need evaluate use of official prebuilt browser runtime versus a source fork, update channel, process control, profile integration and redistribution. | High-priority feasibility study; do not attempt full source build in current project without a concrete build/storage plan. |
| CEF + CefSharp (BSD) | CefSharp provides WPF/WinForms Chromium controls; official site states full build adds about 120 MB. CEF documents a Chrome runtime in addition to Alloy. CEF forum/docs show extension API availability depends on runtime and supported APIs; older Alloy runtime is not a complete Chrome-extension implementation. | Potential embeddable Chromium replacement, but cannot assume blanket Chrome Web Store compatibility. Need prove Chrome runtime can be hosted correctly in the selected WPF integration, test MV2/MV3 APIs and toolbar/extension UI, and measure package/RAM impact. | Candidate only; do not replace WebView2 until a compatibility spike passes the user's required extension set. |
| Current WebView2 | Already referenced in `Komoo.App.csproj`; current app uses WebView2 tabs and a special extension handler. | Smallest migration cost, but Microsoft's runtime is not Brave and supported extension APIs are limited. | Interim host only; not accepted as satisfying full browser/extension requirement. |

### Downloads and media

| Capability | Upstream candidate | Evidence / license | Integration direction |
|---|---|---|---|
| General segmented downloads | aria2 1.37.0 already pinned in current code/release records; GPL-2.0-or-later | `Aria2Downloader.cs` launches an external aria2 process rather than reimplementing transfer protocol. | Retain upstream engine. Move its executable, version, config and lifecycle into an independently updated Downloader component. Keep only a thin queue/UI adapter if it remains necessary. |
| Site-aware media extraction/download | yt-dlp | Official project provides standalone Windows 10+ x64 `yt-dlp.exe`; project license is Unlicense, but bundled dependencies carry separate licenses/notices. | Candidate for a separate Media Extraction component, distinct from aria2. Inspect extractor behavior, dependencies and current source before pinning. |
| Local/video playback | mpv / libmpv | Official Windows releases provide libmpv DLLs; mpv is GPL-2.0-or-later by default and can be built LGPL-2.1-or-later with `-Dgpl=false`. Windows release variants differ in included optional features. | Strong player-engine candidate for a separate Player component. Choose exact LGPL/GPL build only after feature and redistribution review; host via a small WPF interop adapter. Do not build a playback engine. |
| Video processing | FFmpeg | Appears as a dependency in the mpv/yt-dlp ecosystem; licensing depends on build configuration and enabled libraries. | Treat as a separately pinned dependency/component or use the selected upstream package's documented build; inventory every codec/library license. Do not independently rebuild codecs. |

### Subtitles and translation

| Candidate | Evidence / license | Fit and constraints | Decision |
|---|---|---|---|
| Subtitle Edit 5 | MIT; official project describes Windows 10 22H2+ support, 380+ subtitle formats, translation, OCR, speech-to-text with Whisper/Qwen3 ASR, and video workflows. | Mature source reference and likely reusable algorithms/modules, but it is a complete Avalonia desktop application, not automatically a drop-in library. Inspect source projects and dependency boundaries to extract only subtitle parsing/synchronization/translation adapters. | Top source-level candidate for subtitle component research. Do not embed its entire UI into KOMOO. |
| whisper.cpp | MIT; native C/C++ inference implementation with Windows support. | Reusable local speech-to-text engine for generating subtitles; model size/CPU/RAM/GPU costs must be measured on the target device. | Candidate ASR engine; not yet selected or packaged. |
| Translation provider/local model | No final candidate selected. | Keep translation engine replaceable: provider adapter or separately managed local model/runtime. Never hard-wire one provider/model into the host. | Research after subtitle parsing/ASR interface is defined. |

### Existing upstream-backed integrations confirmed in source

- **uKick**: `tools/KickExtension/Build-KickTools.ps1` checks out exact commit `1f8549494986ee0d1f548dda85ad6c0e45c004cb`, copies the `chromium/` extension source, preserves upstream LICENSE and README, and applies a documented set of changes. This is a good upstream-reuse pattern. However, `MainWindow.cs` currently loads the packaged Kick Tools from `AppContext.BaseDirectory/tools/kick-tools`, not from the generic component content store. Therefore it is not yet independently updated through the component updater.
- **aria2**: `Aria2Downloader.cs` is an adapter that starts `aria2c.exe`; `DownloadManagerWindow.cs` currently resolves the engine at `AppContext.BaseDirectory/tools/aria2c.exe`. This is a reusable upstream engine but not yet an independent component.
- **TubeSize**: `HlsEstimator.cs` contains a source adaptation of TubeSize's HLS variant parsing/estimation. The current all-site measurement tracker and ledger remain first-party. Inspect TubeSize's modules before deciding whether to replace or extend them; do not confuse measured bytes with estimated HLS consumption.
- **uBlock Origin Lite**: official upstream repository is GPL-3.0. The current tree has a WebView2 runtime handler and draft manifest, but `ComponentUpdateConfiguration.PinnedPublicKeyPem` is null and the UI explicitly says signed downloads are not configured. Thus production component feed/update is not ready in main. A probe or extension package does not prove live ad blocking for the user.

### Browser architecture caution

CEF is not automatically equivalent to Chrome/Brave extension support. The official CEF documentation exposes a list of supported APIs via `chrome://extensions-support`, and its Chrome runtime has different hosting/UI requirements from the Alloy runtime. The official CEF forum has also documented limitations around managing extensions in off-screen mode. Therefore the next browser decision must be based on an explicit acceptance matrix of the user's desired extensions and the exact runtime—not on the claim that "CEF is Chromium, therefore every Chrome extension works."

### Source references consulted

- Brave source/build: https://github.com/brave/brave-browser and https://github.com/brave/brave-core
- CefSharp / CEF: https://github.com/cefsharp/CefSharp and https://chromiumembedded.github.io/cef/architecture.html
- CEF extension API notes: https://cef-builds.spotifycdn.com/docs/124.0/classCefRequestContext.html and https://magpcss.org/ceforum/viewtopic.php?p=57455
- aria2: https://github.com/aria2/aria2
- yt-dlp: https://github.com/yt-dlp/yt-dlp
- mpv: https://github.com/mpv-player/mpv
- Subtitle Edit: https://github.com/SubtitleEdit/subtitleedit
- whisper.cpp: https://github.com/ggml-org/whisper.cpp
- TubeSize: https://github.com/MohamedSayed0573/TubeSize_Extension
- uBlock Origin Lite: https://github.com/uBlockOrigin/uBOL-home


## Reconciled prior browser decision and CI evidence

### Browser decision must be preserved
A prior user decision recorded on 2026-12-30 explicitly rejected a full Brave/Chromium fork as the default because of its large source/build/storage burden. The chosen direction was selective reuse of independent components while retaining WebView2 as the interim host. The PR #37 branch contains `docs/SELECTIVE_BROWSER_COMPONENTS.md` and an updated `docs/BROWSER_FOUNDATION_ASSESSMENT.md` recording this decision. This audit therefore does **not** recommend starting a full Brave source build. It recommends proving the exact extension/API support required under the existing host, and only reopening the browser foundation if a concrete requirement cannot be met and the user approves.

### Existing CI evidence discovered on stacked branches
These results are useful engineering evidence but do not override the user's report that the delivered baseline does not work for them. They also do not validate the code currently in main unless the exact source head is identical.

- PR #37 Build run `52837226655`: GitHub Actions reports success for core/usage tests, component signing/packaging tests, a live WebView2 uBOL enable/disable/update/rollback probe, publish, aria2 packaging, app smoke, in-app updater UI, and MSI migration/delta integrity. The component-release and release jobs were skipped. PR #37 is not merged to main and is stacked on PR #26.
- PR #37 Real App run `52837226928`: GitHub Actions reports success for app publish, aria2 runtime packaging, and `tests/app-test.ps1`. This is automated Windows-runner evidence, not the user's device.
- PR #26 run `52736194282`: Build job success, including MSI migration/profile preservation and delta package integrity. A parallel run `52736179891` failed at the MSI migration/delta integrity step. These runs are not a blanket pass for the current PR #26 head; the PR is a 280-commit stacked branch and must be reviewed at exact head.
- PR #34 explicitly says its password vault and subtitle files are not wired to the app UI; do not treat those source files as user-facing features.
- PR #11 is an adblock probe-only PR and does not change the application.

The correct conclusion is: some isolated CI probes pass on particular unmerged branch heads, but the integrated product has not achieved user acceptance. Preserve the successful tests as narrow evidence; do not label the delivered app functional.


## Component updater source-level gap review — 2026-12-31

Inspected the complete relevant paths in `ComponentUpdateManager.cs` on `main` (not a runtime test): manifest validation, install/activation, enable/disable, rollback, history and safe ZIP extraction.

### Existing safeguards worth preserving
- ECDSA signature verification over exact manifest bytes; HTTPS manifest/package URLs; package size and SHA-256 checks.
- Manifest schema/app compatibility checks, component ID validation and per-component update gates.
- Staged immutable version directories and an active-pointer switch; prior version retained for rollback.
- ZIP entry count/expanded-size limits, rooted/path traversal/reserved Windows name checks and symlink rejection.
- Enable/disable and rollback attempt to restore prior pointer/runtime state if activation throws.

### Gaps that block calling this a general extension manager
1. **No runtime type in the current package schema.** The updater cannot distinguish data-pack, WebView2 browser extension, helper process, native library or managed adapter. Therefore it cannot apply type-specific validation, lifecycle or permissions.
2. **Missing-handler ambiguity:** `ComponentRuntimeRegistry.ApplyAsync` returns `false` when no handler is registered. The installer/enable/rollback paths currently await it but do not check that return value. An executable component can therefore be marked active/enabled even though no runtime handler actually activated it. Add an explicit component runtime policy: data-only packages may omit a handler; executable packages must have the matching handler and fail closed otherwise.
3. **No permission/capability enforcement.** The manifest has no permissions, declared origins, process launch allowlist, filesystem ownership or UI contribution declarations.
4. **No process supervisor.** No standard start/stop, timeout, crash/restart, environment/argument policy, health check or secret-redaction contract for helper processes.
5. **No dependency resolver.** Package dependencies and compatibility constraints between components are not represented or activated transactionally.
6. **No generic UI contribution SDK.** A component cannot register a stable toolbar command, panel, settings page or menu item through a versioned host contract.
7. **No general uninstall/data lifecycle.** Enable/disable and rollback exist, but an explicit safe uninstall API and separate preserve/delete-data behavior were not found in this updater path.
8. **Trust root is not configured in the app.** `ComponentUpdateConfiguration.PinnedPublicKeyPem` is null on main, so production signed-feed operations are unavailable by design until a key is generated, reviewed and pinned.
9. **Schema migration risk.** Current schema v1 is only app ID + compatibility + component ID/version/URL/size/hash/release notes. Do not add the richer manifest proposal by silently changing JSON fields; implement explicit schema versioning/backward compatibility and tests.

### Immediate implementation order (after upstream research/coordination)
- First add tests around current updater behavior, especially missing handler, rollback activation failure, corrupt/oversized archives, path traversal and signature tampering.
- Extend the existing schema with a versioned runtime descriptor and capability declaration; do not create a second updater.
- Make activation outcome explicit and fail closed for executable runtime types.
- Add helper-process supervisor and WebView2 extension adapter as separate runtime handlers; retain process separation for upstream engines.
- Add dependency checks, UI contribution contract and uninstall/data-retention policy only after their interfaces are reviewed.
- Generate/pin production signing material only through a controlled release secret process; never commit a private key or accept a public key from the manifest itself.

These are source-inspection findings, not a claim of reproduced defects on the user's device. No application code was changed in this audit.


## 2026-12-31 — deeper review of existing component UI, package notices and live probes

### What is already present (do not rebuild)
- The current update window already displays locally installed components when the signed feed is unavailable, and exposes enable/disable and rollback controls while preserving installed files. It explicitly explains that changes without a registered runtime adapter take effect on next use/restart. Do not rebuild this UI from scratch.
- The signed feed remains deliberately unavailable in production because ComponentUpdateConfiguration.PinnedPublicKeyPem is null. This is a safety gate, not a reason to ship an unpinned key. A release signing private key must remain outside the repository; pin only its reviewed matching public key.
- Component release scripts already test ECDSA key-pair generation, exact manifest-byte signing, package size/hash metadata, stable release URLs, key mismatch rejection and unsafe package paths. Keep these safeguards and extend the suite rather than replacing them.
- Main currently contains the uBlock Origin Lite GPL-3.0 license text under release/components/adblock/LICENSE, plus a NOTICE file. The existing bundled package therefore has an explicit copyleft compliance obligation; preserve the license, notices, source availability and corresponding distribution obligations for the exact pinned upstream revision/build.
- Main contains a uKick Apache-2.0 notice pinned to upstream commit 1f8549494986ee0d1f548dda85ad6c0e45c004cb. The documented build trims native messaging, popup/options/background worker and broad optional host permissions, and narrows Kick hosts. Keep that transformation script and source attribution; verify the produced extension manifest and permissions against the exact built package.

### Confirmed gaps / risks
- ComponentUpdatesWindow has no uninstall/remove action. Disable and rollback are not equivalent to uninstall. Add a separate uninstall lifecycle only after defining data retention: remove executable payload and profile registration, preserve user data by default, and require explicit confirmation for data deletion.
- The update UI's local-only path is active while the public key is null; users can manage installed components but cannot fetch updates. Do not imply that independent component updates are live until the public key is safely pinned and a real signed feed is published.
- The current runtime registry has a boolean return for “handler found”, but the update manager ignores that boolean after changing the active pointer. This can report an executable extension update as installed even if it was never activated. A runtime-type-aware schema and fail-closed executable activation are required before enabling generic executable components. Do not solve this with a global “handler required” rule because data packs legitimately have no runtime handler.
- The WebView2 extension handler identifies an installed extension by display Name, not stable extension ID. Display names may be localized/manifest-derived and can collide. Before multiple third-party extensions are supported, bind the handler to the expected manifest ID, verify the installed ID and source folder, and test same-name/different-ID and same-ID/reinstall cases.
- WebView2 does not copy extension contents into its profile; it loads from the supplied source folder. Mutating an installed version folder can cause the extension to be removed. Use immutable version directories and register the exact active path. Update must stage a new immutable path and safely replace the installed extension only after validation.
- Current component manager has no dependency graph/resolver, permission grant model, helper-process supervisor, generic UI contribution API or explicit uninstall/data-retention API. The proposed contract documents these as missing; it does not mean they exist.

### Current CI evidence — Claude's extension-probe branch
- At the latest review, TubeSize's upstream checkout and build step completed successfully on the Windows runner. The actual WebView2 runtime probe step was still running; this is not a pass.
- A separate integrated Build workflow was also still running its live uBlock Origin Lite enable/disable/update/rollback probe. Earlier core and usage test steps plus signing/package script tests had completed successfully, but publish, aria2 runtime verification and application smoke/navigation had not yet run.
- Do not close either test as successful until the final workflow conclusion and the relevant probe output/artifacts are inspected. The extension source building successfully alone does not prove WebView2 runtime compatibility or useful traffic accounting.


## 2026-12-31 — new runtime evidence (CI)
- TubeSize dedicated WebView2 probe run 52869975355: **PASS**. The exact pinned upstream source built unchanged, installed in WebView2, processed a known 5 MiB transfer, and its dashboard showed the expected 5 MB usage range. Scope is limited to that test scenario; permissions/privacy and production packaging remain open.
- Integrated Build run 52869975264: the live uBlock Origin Lite enable/disable/update/rollback probe passed. Core tests, usage tests, component signing/package tests, app publish, pinned aria2 runtime verification and dependency inventory also passed. At the latest status check, the overall workflow was still running at app startup/screenshot smoke; navigation and updater UI tests remained pending. Do not call the integrated workflow a PASS until the final conclusion is successful.
- These are the first concrete CI runtime proofs for TubeSize and uBOL, but they are not user-tested release features and do not make the production component feed available.


## 2026-12-31 — integrated Windows CI final result
- Build run 52869975264: **completed / success**. The test sequence passed core and usage tests, component signing/packaging, live uBOL lifecycle probe, win-x64 publish, pinned aria2 runtime verification, dependency inventory, app startup/screenshot smoke, real app navigation and in-app updater UI test.
- TubeSize run 52869975355: **completed / success**; log confirms 5.24 MB recorded for the known 5 MiB transfer and uploaded a screenshot artifact.
- Both runs are CI-level evidence against the main snapshot. They do not certify the user's installed Windows 10 environment or establish that all KOMOO features are complete. No new release was published from these probe commits. Non-fatal MSB3277 WindowsBase conflict warnings remain in the TubeSize test harness.


## 2026-12-31 — detailed successful runtime evidence from Build job logs
- The live adblock probe ran on WebView2 Runtime 158.0.4370.61: baseline 5/5 test ad scripts and ordinary-script control were reachable; with uBlock enabled, 2/5 ad scripts were blocked while ordinary script still loaded; after disabling, all 5/5 ad scripts loaded again. The same probe verified KOMOO Kick Tools content script/module resources and independent disable/re-enable. It ended with ADBLOCK RUNTIME PROBE PASSED. This is a focused regression test, not a broad ad-block effectiveness benchmark.
- Kick Tools packaging logged 391,987 bytes and confirmed the pinned uKick source was sanitized: background/native messaging/remote optional permissions removed, HTTPS Kick-only scope retained. Apache-2.0 attribution and source pin are preserved.
- App UI automation passed: first/second tabs and home page, close-tab behavior and renderer count, page reload after restart, updater UI automation IDs and feed status, Download Manager opening and controls, Kick Monitor toolbar toggle, Kick Tools independently disabled/re-enabled, Network Usage Monitor open/close and clear-history UI.
- Download Manager performed a real loopback HTTP transfer through the UI, compared the downloaded file SHA-256 with the local source, removed the completed item, closed/reopened the app and manager, and verified completed download/progress persisted. This is much stronger than a static control check, though still not a public internet download or a user-PC test.
- App startup smoke reported window title KOMOO 0.1.2. The self-contained win-x64 publish artifact uploaded by CI was 72,276,166 bytes (~69 MiB). This is a CI artifact, not a public release; it does not demonstrate delta update behavior.


### Acceptance interpretation guardrails
- The TubeSize probe confirms one synthetic 5 MiB transfer is attributed in its dashboard. It does not establish complete traffic accounting for every browser request, every media site or every user environment.
- The uBlock test uses five known ad-script URLs plus one ordinary-script control. It blocked 2/5 in the enabled case and restored all 5/5 when disabled; record this exact result rather than calling it comprehensive ad blocking.
- The app test logs verify local Kick playback-memory logic and toolbar UI, not a live Kick account/session or real Kick stream behavior. Live Kick acceptance remains outstanding.
- The Download Manager did complete a real loopback HTTP transfer and SHA-256 comparison, then persisted completed state through app restart. This is stronger than UI-only evidence but does not yet prove external-site downloads, segmentation behavior, pause/resume under network interruption, or long-run queue stability.
- The update window and updater controls are present in the tested app, but production component update download/verification/rollback against a published signed feed remains blocked until a reviewed public key is pinned and a feed is published. The CI uBOL probe exercises a test/runtime path, not that production feed.
